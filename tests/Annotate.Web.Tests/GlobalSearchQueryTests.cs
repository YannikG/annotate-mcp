using Annotate.Plans;
using Annotate.Plans.Application;
using Annotate.Web;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class GlobalSearchQueryTests : IDisposable
{
    private readonly string connectionString = $"Data Source=file:search-{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly string root = Path.Combine(Path.GetTempPath(), "annotate-search-" + Guid.NewGuid().ToString("N"));
    private readonly SqliteConnection keepAlive;
    private readonly ServiceProvider host;
    private readonly IPlans plans;
    private readonly IDocuments documents;

    public GlobalSearchQueryTests()
    {
        keepAlive = new SqliteConnection(connectionString);
        keepAlive.Open();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        host = services.BuildServiceProvider();
        plans = host.GetRequiredService<IPlans>();
        documents = host.GetRequiredService<IDocuments>();
    }

    public void Dispose()
    {
        host.Dispose();
        keepAlive.Dispose();
    }

    [Fact]
    public async Task FindsAProjectAPlanAndADocumentWithTheirLinksAndProjectNames()
    {
        SubmitOutcome.Created plan = await SubmitPlan("Kitchen", "Rollout schedule");
        DocumentSubmitOutcome.Created document = await SubmitDocument("Kitchen", "Rollout notes");

        SearchResults byProject = await Search("kitchen");
        SearchResults byTitle = await Search("rollout");

        SearchHit project = Assert.Single(byProject.Projects);
        Assert.Equal(("Kitchen", "/projects/" + plan.Project.Value), (project.Title, project.Href));
        Assert.Null(project.ProjectName);
        SearchHit planHit = Assert.Single(byTitle.Plans);
        Assert.Equal(("Rollout schedule", "Kitchen", "/plans/" + plan.Plan.Value), (planHit.Title, planHit.ProjectName, planHit.Href));
        SearchHit documentHit = Assert.Single(byTitle.Documents);
        Assert.Equal(("Rollout notes", "Kitchen", "/documents/" + document.Document.Value), (documentHit.Title, documentHit.ProjectName, documentHit.Href));
        Assert.Empty(byTitle.Projects);
    }

    [Fact]
    public async Task MatchesAFuzzySubsequenceIgnoringCaseAndUmlauts()
    {
        await SubmitPlan("Kitchen", "Übersicht der Speicher");
        await SubmitPlan("Kitchen", "Unrelated");

        SearchResults fuzzy = await Search("üBRSCHT");
        SearchResults spaced = await Search("ueber");

        Assert.Equal("Übersicht der Speicher", Assert.Single(fuzzy.Plans).Title);
        Assert.Empty(spaced.Plans);
    }

    [Fact]
    public async Task ListsTheBestMatchFirstAndBreaksTiesByNewestUpdate()
    {
        await SubmitPlan("Kitchen", "xrxexvx");
        await SubmitPlan("Kitchen", "Preview");
        SubmitOutcome.Created tieOlder = await SubmitPlan("Kitchen", "Revisit");
        SubmitOutcome.Created tieNewer = await SubmitPlan("Kitchen", "Revamp");
        await Touch("plans", tieOlder.Plan.Value, "2020-01-01T00:00:00.0000000+00:00");
        await Touch("plans", tieNewer.Plan.Value, "2030-01-01T00:00:00.0000000+00:00");

        SearchResults results = await Search("rev");

        Assert.Equal(["Revamp", "Revisit", "Preview", "xrxexvx"], results.Plans.Select(hit => hit.Title));
    }

    [Fact]
    public async Task KeepsTheFiveBestOfEachGroup()
    {
        for (int index = 0; index < 7; index++)
        {
            await SubmitPlan("Shop" + index, "Shopping plan " + index);
            await SubmitDocument("Shop" + index, "Shopping doc " + index);
        }

        SearchResults results = await Search("shop");

        Assert.Equal((5, 5, 5), (results.Projects.Count, results.Plans.Count, results.Documents.Count));
    }

    [Fact]
    public async Task LeavesOutAnArchivedPlanAnArchivedDocumentAndAnArchivedProject()
    {
        SubmitOutcome.Created shelvedPlan = await SubmitPlan("Kitchen", "Needle shelved plan");
        await SubmitPlan("Kitchen", "Needle active plan");
        DocumentSubmitOutcome.Created shelvedDocument = await SubmitDocument("Kitchen", "Needle shelved document");
        await SubmitDocument("Kitchen", "Needle active document");
        Assert.IsType<PlanChange.Done>(await plans.ArchivePlanAsync(shelvedPlan.Plan, CancellationToken.None));
        Assert.IsType<DocumentChange.Done>(await documents.ArchiveAsync(shelvedDocument.Document, CancellationToken.None));
        SubmitOutcome.Created closed = await SubmitPlan("Needle closed", "Plan inside closed");
        await SubmitDocument("Needle closed", "Document inside closed");
        Assert.IsType<ProjectChange.Done>(await plans.ArchiveProjectAsync(closed.Project, CancellationToken.None));

        SearchResults results = await Search("needle");
        SearchResults inside = await Search("inside");

        Assert.Equal("Needle active plan", Assert.Single(results.Plans).Title);
        Assert.Equal("Needle active document", Assert.Single(results.Documents).Title);
        Assert.Empty(results.Projects);
        Assert.Empty(inside.Plans);
        Assert.Empty(inside.Documents);
    }

    [Fact]
    public async Task AnEmptyOrBlankQueryFindsNothing()
    {
        await SubmitPlan("Kitchen", "Anything");

        Assert.Equal(SearchResults.Empty, await Search(""));
        Assert.Equal(SearchResults.Empty, await Search("   "));
    }

    private Task<SearchResults> Search(string query) =>
        new SqliteGlobalSearch(connectionString).SearchAsync(query, CancellationToken.None);

    private async Task Touch(string table, string id, string updatedAt)
    {
        await using SqliteCommand command = keepAlive.CreateCommand();
        command.CommandText = $"UPDATE {table} SET updated_at = $at WHERE id = $id";
        command.Parameters.AddWithValue("$at", updatedAt);
        command.Parameters.AddWithValue("$id", id);
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    private async Task<SubmitOutcome.Created> SubmitPlan(string project, string title)
    {
        SubmitOutcome outcome = await plans.SubmitAsync(
            new SubmitRevision("# Plan\n", title, Path.Combine(root, project), null, null, null, null, "Cursor", "Grok 4.7"),
            CancellationToken.None);
        return Assert.IsType<SubmitOutcome.Created>(outcome);
    }

    private async Task<DocumentSubmitOutcome.Created> SubmitDocument(string project, string title)
    {
        DocumentSubmitOutcome outcome = await documents.SubmitAsync(
            new SubmitDocument("# " + title + "\n", null, Path.Combine(root, project), null, null, "Cursor", "Grok 4.7"),
            CancellationToken.None);
        return Assert.IsType<DocumentSubmitOutcome.Created>(outcome);
    }
}