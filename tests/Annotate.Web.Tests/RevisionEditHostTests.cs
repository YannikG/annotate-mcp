using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class RevisionEditHostTests
{
    [Fact]
    public async Task PlanEditsOverMcpOpenAReviewOfTheWholeRevision()
    {
        await using AnnotateApp app = new();
        using HttpClient client = app.CreateClient();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        const string Markdown = "# Storage\n\nKeep SQLite.\n\n```sh\nrm -rf data\nls\n```\n";

        string first = await Call(client, "annotate_plan", new Dictionary<string, object?>
        {
            ["plan"] = Markdown,
            ["cwd"] = folder,
            ["agent"] = "Cursor",
            ["model"] = "claude-opus-4",
        });
        string second = await Call(client, "annotate_plan", new Dictionary<string, object?>
        {
            ["edits"] = new[] { new Dictionary<string, string> { ["oldText"] = "rm -rf data\n", ["newText"] = "" } },
            ["previousReviewId"] = Value(first, "Review ID: "),
            ["cwd"] = folder,
            ["agent"] = "Cursor",
            ["model"] = "claude-opus-4",
        });

        Assert.Contains("Revision: 2", second, StringComparison.Ordinal);
        IReviews reviews = app.Services.GetRequiredService<IReviews>();
        ReviewDetail review = Assert.IsType<ReviewDetail>(
            await reviews.FindAsync(new ReviewId(Value(second, "Review ID: ")), CancellationToken.None));
        RevisionDetail revision = Assert.IsType<RevisionDetail>(
            await app.Services.GetRequiredService<IPlans>().RevisionAsync(new Annotate.Plans.Application.RevisionId(review.RevisionId.Value), CancellationToken.None));
        Assert.Equal("# Storage\n\nKeep SQLite.\n\n```sh\nls\n```\n", revision.Markdown);
    }

    [Fact]
    public async Task DocumentEditsReturnAPendingReviewAndRefusalsWriteNothing()
    {
        await using AnnotateApp app = new();
        IDocumentHost host = app.Services.GetRequiredService<IDocumentHost>();
        IDocuments documents = app.Services.GetRequiredService<IDocuments>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        string first = await host.SubmitAsync(
            new DocumentSubmission("# Audit\n\nScope stays.\n", null, null, null, folder, "Cursor", "grok-4.7", null, null),
            "localhost",
            CancellationToken.None);
        string reviewId = Value(first, "Review ID: ");

        Assert.Equal(
            "Error: Send either the full text or edits, not both.",
            await host.SubmitAsync(
                new DocumentSubmission("# Audit\n", null, reviewId, null, folder, "Cursor", "grok-4.7", null, null, Edits: [new("Scope", "Aim")]),
                "localhost",
                CancellationToken.None));
        string second = await host.SubmitAsync(
            new DocumentSubmission(null, null, reviewId, null, folder, "Cursor", "grok-4.7", null, null, Edits: [new("Scope", "Aim")]),
            "localhost",
            CancellationToken.None);

        Assert.Contains("Document review status: pending.", second, StringComparison.Ordinal);
        DocumentDetail detail = Assert.IsType<DocumentDetail>(
            await documents.DocumentAsync(new DocumentId(Value(first, "Document ID: ")), CancellationToken.None));
        Assert.Equal(2, detail.Revisions.Count);
    }

    [Fact]
    public async Task SubmitToolsTakeEditsAndNoLongerRequireTheFullText()
    {
        await using AnnotateApp app = new();
        using HttpClient client = app.CreateClient();
        using JsonDocument listed = JsonDocument.Parse(await Post(client, "tools/list", new Dictionary<string, object?>()));

        foreach ((string tool, string text) in new[] { ("annotate_plan", "plan"), ("annotate_document", "document") })
        {
            JsonElement schema = listed.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
                .Single(item => item.GetProperty("name").GetString() == tool)
                .GetProperty("inputSchema");
            JsonElement edit = schema.GetProperty("properties").GetProperty("edits").GetProperty("items").GetProperty("properties");
            Assert.True(edit.TryGetProperty("oldText", out _));
            Assert.True(edit.TryGetProperty("newText", out _));
            string[] required = schema.TryGetProperty("required", out JsonElement names)
                ? names.EnumerateArray().Select(name => name.GetString()!).ToArray()
                : [];
            Assert.DoesNotContain(text, required);
        }
    }

    private static async Task<string> Call(HttpClient client, string tool, IReadOnlyDictionary<string, object?> arguments)
    {
        using JsonDocument response = JsonDocument.Parse(
            await Post(client, "tools/call", new Dictionary<string, object?> { ["name"] = tool, ["arguments"] = arguments }));
        return response.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;
    }

    private static async Task<string> Post(HttpClient client, string method, IReadOnlyDictionary<string, object?> parameters)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "/mcp");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        request.Content = new StringContent(
            JsonSerializer.Serialize(new Dictionary<string, object?> { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method, ["params"] = parameters }),
            Encoding.UTF8,
            "application/json");
        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();
        string? data = body.Split('\n').FirstOrDefault(line => line.StartsWith("data: ", StringComparison.Ordinal));
        return data is null ? body : data["data: ".Length..];
    }

    private static string Value(string text, string label) =>
        text.Split('\n').First(line => line.StartsWith(label, StringComparison.Ordinal))[label.Length..].TrimEnd('\r');
}