using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class NumberingSubmitTests
{
    [Theory]
    [InlineData("# Plan\n\nCited [^cache] and [^a].\n\n[^a]: One.\n", "Reference [^cache] has no definition.")]
    [InlineData("# Plan\n\nSee [@fig:flow].\n\nTable: Cost {#tab:cost}\n| A |\n| --- |\n| 1 |\n", "Cross-reference [@fig:flow] has no figure.")]
    [InlineData("# Plan\n\nSee [@tab:cost].\n\n![a](https://example.com/a.png)\n\nFigure: Flow {#fig:flow}\n", "Cross-reference [@tab:cost] has no table.")]
    public async Task AMissingTargetRefusesThePlanAndInsertsNothing(string markdown, string error)
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();

        SubmitOutcome outcome = await plans.SubmitAsync(PlanRequest(markdown, folder), CancellationToken.None);

        Assert.StartsWith(error, Assert.IsType<SubmitOutcome.Refused>(outcome).Error);
        Assert.Empty(await plans.ProjectsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AMissingDefinitionRefusesTheNextPlanRevision()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(PlanRequest("# Plan\n", folder), CancellationToken.None));

        SubmitOutcome next = await plans.SubmitAsync(
            PlanRequest("# Plan\n\nCited [^gone] and [^a].\n\n[^a]: One.\n", folder, first.Revision.Value),
            CancellationToken.None);

        Assert.StartsWith("Reference [^gone] has no definition.", Assert.IsType<SubmitOutcome.Refused>(next).Error);
        PlanDetail plan = Assert.IsType<PlanDetail>(await plans.PlanAsync(first.Plan, CancellationToken.None));
        Assert.Single(plan.Revisions);
    }

    [Fact]
    public async Task ADocumentWithAMissingTargetIsRefusedAndInsertsNothing()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IDocuments documents = host.GetRequiredService<IDocuments>();

        DocumentSubmitOutcome outcome = await documents.SubmitAsync(
            new SubmitDocument("# Audit\n\nSee [@tab:none].\n\n![a](https://example.com/a.png)\n\nFigure: Flow {#fig:flow}\n", null, Folder(), null, null, "Cursor", "claude-opus-4"),
            CancellationToken.None);

        Assert.StartsWith(
            "Cross-reference [@tab:none] has no table.",
            Assert.IsType<DocumentSubmitOutcome.Refused>(outcome).Error);
        Assert.Empty(await plans.ProjectsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ADefinitionNeverCitedIsAccepted()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();

        SubmitOutcome outcome = await plans.SubmitAsync(
            PlanRequest("# Plan\n\nNothing cites it.\n\n[^spare]: A. Author, \"Spare,\" 2024.\n", Folder()),
            CancellationToken.None);

        Assert.IsType<SubmitOutcome.Created>(outcome);
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

    private static SubmitRevision PlanRequest(string markdown, string folder, string? parent = null) =>
        new(markdown, null, folder, null, parent, null, null, "Cursor", "claude-opus-4");
}