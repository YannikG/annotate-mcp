using Annotate.Plans;
using Annotate.Plans.Application;
using Annotate.Reviews;
using Annotate.Reviews.Application;
using Annotate.Web;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using ReviewRevisionId = Annotate.Reviews.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class ProjectPlanPageQueryTests
{
    [Fact]
    public async Task DatabaseReturnsOnePageAndLeavesUnreviewedPlansOffTheStatusTabs()
    {
        string connectionString = $"Data Source=file:pages-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        Clock clock = new();
        ServiceCollection services = new();
        services.AddSingleton<TimeProvider>(clock);
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IPlans plans = host.GetRequiredService<IPlans>();
        IReviews reviews = host.GetRequiredService<IReviews>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-pages-" + Guid.NewGuid().ToString("N"));
        ProjectId project = default;
        for (int index = 0; index < 21; index++)
        {
            project = await Approve(plans, reviews, clock, folder, index.ToString("00"), null);
        }

        SubmitOutcome.Created stale = await Submit(plans, folder, "Stale", null);
        await ApproveRevision(reviews, clock, stale.Revision.Value);
        await Submit(plans, folder, "Stale", stale.Revision.Value);
        await Submit(plans, folder, "Bare", null);
        SubmitOutcome.Created shelved = await Submit(plans, folder, "Shelved", null);
        await ApproveRevision(reviews, clock, shelved.Revision.Value);
        Assert.IsType<PlanChange.Done>(await plans.ArchivePlanAsync(shelved.Plan, CancellationToken.None));
        await Approve(plans, reviews, clock, folder + "-other", "Elsewhere", null);

        SqliteProjectPlanPages pages = new(connectionString);
        ProjectPlanListing first = await pages.PageAsync(project, ProjectPlanTab.Approved, 1, null, CancellationToken.None);
        ProjectPlanListing second = await pages.PageAsync(project, ProjectPlanTab.Approved, 2, null, CancellationToken.None);
        ProjectPlanListing third = await pages.PageAsync(project, ProjectPlanTab.Approved, 3, null, CancellationToken.None);
        ProjectPlanListing repeated = await pages.PageAsync(project, ProjectPlanTab.Approved, 0, null, CancellationToken.None);
        ProjectPlanListing archived = await pages.PageAsync(project, ProjectPlanTab.Archived, 1, null, CancellationToken.None);
        ProjectPlanListing pending = await pages.PageAsync(project, ProjectPlanTab.Pending, 1, null, CancellationToken.None);

        Assert.Equal(21, first.Approved);
        Assert.Equal(23, first.ActivePlans);
        Assert.Equal(1, first.Archived);
        Assert.Equal(0, first.Pending);
        Assert.Equal(0, first.Changes);
        Assert.Equal(20, first.Rows.Count);
        Assert.Equal("20", first.Rows[0].Title);
        Assert.DoesNotContain(first.Rows, row => row.Title is "00" or "Stale" or "Bare" or "Shelved" or "Elsewhere");
        Assert.Equal("00", Assert.Single(second.Rows).Title);
        Assert.Equal(21, second.Approved);
        Assert.Empty(third.Rows);
        Assert.Equal(21, third.Approved);
        Assert.Equal(first.Rows[0].Title, repeated.Rows[0].Title);
        Assert.Equal("Shelved", Assert.Single(archived.Rows).Title);
        Assert.Null(archived.Rows[0].ReviewId);
        Assert.Empty(pending.Rows);
        Assert.DoesNotContain(archived.Rows, row => row.Title == "20");

        ProjectPlanListing everything = await pages.PageAsync(project, ProjectPlanTab.All, 1, null, CancellationToken.None);
        ProjectPlanListing rest = await pages.PageAsync(project, ProjectPlanTab.All, 2, null, CancellationToken.None);
        ProjectPlanRow[] active = [.. everything.Rows, .. rest.Rows];
        Assert.Equal((20, 23), (everything.Rows.Count, active.Length));
        Assert.Null(Assert.Single(active, row => row.Title == "Bare").Status);
        Assert.Single(active, row => row.Title == "Stale");
        Assert.DoesNotContain(active, row => row.Title is "Shelved" or "Elsewhere");

        ProjectPlanListing filtered = await pages.PageAsync(project, ProjectPlanTab.Approved, 1, "1", CancellationToken.None);
        Assert.Equal(["19", "18", "17", "16", "15", "14", "13", "12", "11", "10", "01"], filtered.Rows.Select(row => row.Title));
        Assert.Equal((11, 0), (filtered.Approved, filtered.Archived));
        ProjectPlanListing shelf = await pages.PageAsync(project, ProjectPlanTab.Archived, 1, "SHEL", CancellationToken.None);
        Assert.Equal("Shelved", Assert.Single(shelf.Rows).Title);
        Assert.Equal(0, shelf.Approved);
    }

    [Fact]
    public async Task TheTitleFilterIgnoresCaseBeyondAscii()
    {
        string connectionString = $"Data Source=file:plan-fold-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IPlans plans = host.GetRequiredService<IPlans>();
        await host.GetRequiredService<IReviews>().PendingAsync(CancellationToken.None);
        string folder = Path.Combine(Path.GetTempPath(), "annotate-plan-fold-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created overview = await Submit(plans, folder, "Übersicht", null);
        await Submit(plans, folder, "Other", null);
        SqliteProjectPlanPages pages = new(connectionString);

        ProjectPlanListing found = await pages.PageAsync(overview.Project, ProjectPlanTab.All, 1, "üBERSICHT", CancellationToken.None);

        Assert.Equal(("Übersicht", 1), (Assert.Single(found.Rows).Title, found.ActivePlans));
    }

    [Fact]
    public async Task AnArchivedPlanWithAnOpenReviewIsOnlyUnderArchived()
    {
        string connectionString = $"Data Source=file:plan-shelf-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IPlans plans = host.GetRequiredService<IPlans>();
        IReviews reviews = host.GetRequiredService<IReviews>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-plan-shelf-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created waiting = await Submit(plans, folder, "Waiting", null);
        SubmitOutcome.Created shelved = await Submit(plans, folder, "Shelved", null);
        foreach (SubmitOutcome.Created plan in new[] { waiting, shelved })
        {
            Assert.IsType<OpenOutcome.Opened>(await reviews.OpenAsync(new ReviewRevisionId(plan.Revision.Value), "# Plan\n", CancellationToken.None));
        }

        Assert.IsType<PlanChange.Done>(await plans.ArchivePlanAsync(shelved.Plan, CancellationToken.None));
        SqliteProjectPlanPages pages = new(connectionString);

        ProjectPlanListing open = await pages.PageAsync(waiting.Project, ProjectPlanTab.Pending, 1, null, CancellationToken.None);
        ProjectPlanListing all = await pages.PageAsync(waiting.Project, ProjectPlanTab.All, 1, null, CancellationToken.None);
        ProjectPlanListing archived = await pages.PageAsync(waiting.Project, ProjectPlanTab.Archived, 1, null, CancellationToken.None);

        Assert.Equal(("Waiting", 1), (Assert.Single(open.Rows).Title, open.Pending));
        Assert.Equal(("Waiting", 1), (Assert.Single(all.Rows).Title, all.ActivePlans));
        Assert.Equal(("Shelved", 1), (Assert.Single(archived.Rows).Title, archived.Archived));
    }

    private static async Task<ProjectId> Approve(
        IPlans plans, IReviews reviews, Clock clock, string folder, string title, string? parent)
    {
        SubmitOutcome.Created created = await Submit(plans, folder, title, parent);
        await ApproveRevision(reviews, clock, created.Revision.Value);
        return created.Project;
    }

    private static async Task ApproveRevision(IReviews reviews, Clock clock, string revision)
    {
        clock.Now = clock.Now.AddDays(1);
        OpenOutcome.Opened opened = Assert.IsType<OpenOutcome.Opened>(
            await reviews.OpenAsync(new ReviewRevisionId(revision), "# Plan\n", CancellationToken.None));
        Assert.IsType<DecideOutcome.Done>(await reviews.ApproveAsync(opened.Id, CancellationToken.None));
    }

    private static async Task<SubmitOutcome.Created> Submit(IPlans plans, string folder, string title, string? parent)
    {
        SubmitOutcome outcome = await plans.SubmitAsync(
            new SubmitRevision("# Plan\n", title, folder, null, parent, null, null, "Cursor", "Grok 4.7"),
            CancellationToken.None);
        return Assert.IsType<SubmitOutcome.Created>(outcome);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}