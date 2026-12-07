using Annotate.Plans.Application;
using Annotate.Web;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class NumberingHostTests
{
    private const string Spare = "# Plan\n\nCited [^used].\n\n[^used]: A. Author, \"Used,\" 2024.\n[^spare]: B. Author, \"Spare,\" 2024.\n";

    [Fact]
    public async Task APlanDefinitionNeverCitedIsAWarningAfterThePendingResult()
    {
        await using AnnotateApp app = new();
        IPlanHost host = app.Services.GetRequiredService<IPlanHost>();

        string text = await host.SubmitAsync(
            new PlanSubmission(Spare, null, null, null, null, null, null, "Cursor", "claude-opus-4"),
            "localhost",
            CancellationToken.None);

        Assert.Contains("plan_status=pending", text, StringComparison.Ordinal);
        Assert.EndsWith(
            "\n\nWarning: reference [^spare] is defined but never cited. It is listed under References without a number.",
            text,
            StringComparison.Ordinal);
        Assert.DoesNotContain("[^used]", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ADocumentDefinitionNeverCitedIsAWarningAfterThePendingResult()
    {
        await using AnnotateApp app = new();
        IDocumentHost host = app.Services.GetRequiredService<IDocumentHost>();

        string text = await host.SubmitAsync(
            new DocumentSubmission(Spare, null, null, null, null, "Cursor", "grok-4.7", null, null),
            "localhost",
            CancellationToken.None);

        Assert.Contains("Document review status: pending.", text, StringComparison.Ordinal);
        Assert.Contains("Warning: reference [^spare] is defined but never cited.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingDefinitionIsAnErrorThatNamesTheKeyAndWritesNoPlan()
    {
        await using AnnotateApp app = new();
        IPlanHost host = app.Services.GetRequiredService<IPlanHost>();

        string text = await host.SubmitAsync(
            new PlanSubmission("# Plan\n\nCited [^cache] and [^a].\n\n[^a]: One.\n", null, null, null, null, null, null, "Cursor", "claude-opus-4"),
            "localhost",
            CancellationToken.None);

        Assert.StartsWith("Error: Reference [^cache] has no definition.", text, StringComparison.Ordinal);
        Assert.Empty(await app.Services.GetRequiredService<IPlans>().ProjectsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task APlanWithoutTheSyntaxHasNoWarning()
    {
        await using AnnotateApp app = new();
        IPlanHost host = app.Services.GetRequiredService<IPlanHost>();

        string text = await host.SubmitAsync(
            new PlanSubmission("# Plan\n\nNo references.\n", null, null, null, null, null, null, "Cursor", "claude-opus-4"),
            "localhost",
            CancellationToken.None);

        Assert.DoesNotContain("Warning", text, StringComparison.Ordinal);
    }
}