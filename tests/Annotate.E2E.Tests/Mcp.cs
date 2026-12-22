using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Annotate.E2E.Tests;

// Seeds data the way an agent does: JSON-RPC tools/call against /mcp.
// Without a folder, the run gets one temporary project folder: a revision must come from its plan's folder.
public sealed class Mcp(HttpClient http, string? projectFolder = null, string agent = "Playwright", string model = "e2e-model")
{
    private readonly string folder = projectFolder ?? Path.Combine(Path.GetTempPath(), "annotate-e2e-project-" + Guid.NewGuid().ToString("N"));

    private int nextId;

    public async Task<Submitted> SubmitPlanAsync(string markdown, string? previousReviewId = null, string? summary = null)
    {
        string text = await CallAsync("annotate_plan", new Dictionary<string, object?>
        {
            ["plan"] = markdown,
            ["summary"] = summary,
            ["previousReviewId"] = previousReviewId,
            ["cwd"] = folder,
            ["agent"] = agent,
            ["model"] = model,
        });
        return new Submitted(Field(text, "Review ID"), Field(text, "Plan ID"), PathOf(Field(text, "Review URL")));
    }

    public async Task<Submitted> SubmitDocumentAsync(string markdown, string title, string? libraryFolder = null, string? previousReviewId = null)
    {
        string text = await CallAsync("annotate_document", new Dictionary<string, object?>
        {
            ["document"] = markdown,
            ["title"] = title,
            ["folder"] = libraryFolder,
            ["previousReviewId"] = previousReviewId,
            ["cwd"] = folder,
            ["agent"] = agent,
            ["model"] = model,
        });
        return new Submitted(Field(text, "Review ID"), Field(text, "Document ID"), PathOf(Field(text, "Review URL")));
    }

    public async Task<Submitted> ReviseDocumentAsync(string previousReviewId, string oldText, string newText)
    {
        string text = await CallAsync("annotate_document", new Dictionary<string, object?>
        {
            ["edits"] = new[] { new Dictionary<string, string> { ["oldText"] = oldText, ["newText"] = newText } },
            ["previousReviewId"] = previousReviewId,
            ["cwd"] = folder,
            ["agent"] = agent,
            ["model"] = model,
        });
        return new Submitted(Field(text, "Review ID"), Field(text, "Document ID"), PathOf(Field(text, "Review URL")));
    }

    public async Task<string> AddImageAsync(string ownerId, string pngBase64, bool toDocument = false)
    {
        string text = await CallAsync("add_image", new Dictionary<string, object?>
        {
            ["contentBase64"] = pngBase64,
            ["mediaType"] = "image/png",
            [toDocument ? "documentId" : "planId"] = ownerId,
        });
        return Field(text, "reference");
    }

    public Task<string> AwaitPlanReviewAsync(string reviewId) =>
        CallAsync("await_plan_review", new Dictionary<string, object?> { ["reviewId"] = reviewId, ["waitSeconds"] = 5 });

    public Task<string> AwaitDocumentReviewAsync(string reviewId) =>
        CallAsync("await_document_review", new Dictionary<string, object?> { ["reviewId"] = reviewId, ["waitSeconds"] = 5 });

    public async Task<string> CallAsync(string tool, IReadOnlyDictionary<string, object?> arguments)
    {
        string body = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["jsonrpc"] = "2.0",
            ["id"] = Interlocked.Increment(ref nextId),
            ["method"] = "tools/call",
            ["params"] = new Dictionary<string, object?> { ["name"] = tool, ["arguments"] = arguments },
        });
        using HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        using HttpResponseMessage response = await http.SendAsync(request);
        string raw = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{tool} returned {(int)response.StatusCode}: {raw}");
        }

        using JsonDocument document = JsonDocument.Parse(Payload(raw));
        if (!document.RootElement.TryGetProperty("result", out JsonElement result))
        {
            throw new InvalidOperationException($"{tool} failed: {raw}");
        }

        string text = string.Concat(result.GetProperty("content").EnumerateArray()
            .Select(item => item.GetProperty("text").GetString()));
        if (result.TryGetProperty("isError", out JsonElement isError) && isError.GetBoolean())
        {
            throw new InvalidOperationException($"{tool} failed: {text}");
        }

        return text;
    }

    // A streamable HTTP response is either plain JSON or server-sent events with the JSON on a data: line.
    private static string Payload(string raw)
    {
        string[] data = raw.Split('\n')
            .Where(line => line.StartsWith("data:", StringComparison.Ordinal))
            .Select(line => line["data:".Length..].Trim())
            .Where(line => line.Length > 0)
            .ToArray();
        return data.Length > 0 ? data[^1] : raw;
    }

    private static string Field(string text, string name)
    {
        Match match = Regex.Match(text, "^" + Regex.Escape(name) + @":\s*(\S+)\s*$", RegexOptions.Multiline);
        return match.Success
            ? match.Groups[1].Value
            : throw new InvalidOperationException($"No {name} in: {text}");
    }

    private static string PathOf(string url) => new Uri(url).PathAndQuery;
}

public sealed record Submitted(string ReviewId, string OwnerId, string ReviewPath);