using Annotate.Plans;
using Annotate.Plans.Application;
using Annotate.Reviews;
using Annotate.Reviews.Application;
using Annotate.Web;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using ReviewRevisionId = Annotate.Reviews.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class ProjectDocumentPageQueryTests
{
    [Fact]
    public async Task RowsCarryDocumentStatesAndOnePage()
    {
        string connectionString = $"Data Source=file:document-pages-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IReviews reviews = host.GetRequiredService<IReviews>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-document-pages-" + Guid.NewGuid().ToString("N"));
        for (int index = 0; index < 20; index++)
        {
            await Submit(documents, folder, "Filler " + index, null);
        }

        DocumentSubmitOutcome.Created open = await Submit(documents, folder, "Open", null);
        await Open(reviews, open.Revision.Value);
        await Submit(documents, folder, "Open", open.Revision.Value);
        DocumentSubmitOutcome.Created frozen = await Submit(documents, folder, "Frozen", null);
        Assert.IsType<DocumentChange.Done>(await documents.SetReadOnlyAsync(frozen.Document, true, CancellationToken.None));
        DocumentSubmitOutcome.Created shelved = await Submit(documents, folder, "Shelved", null);
        await Open(reviews, shelved.Revision.Value);
        Assert.IsType<DocumentChange.Done>(await documents.ArchiveAsync(shelved.Document, CancellationToken.None));

        SqliteProjectDocumentPages pages = new(connectionString);
        ProjectDocumentListing first = await pages.PageAsync(open.Project, ProjectDocumentTab.Active, 1, null, null, CancellationToken.None);
        ProjectDocumentListing second = await pages.PageAsync(open.Project, ProjectDocumentTab.Active, 2, null, null, CancellationToken.None);
        ProjectDocumentListing archived = await pages.PageAsync(open.Project, ProjectDocumentTab.Archived, 1, null, null, CancellationToken.None);

        Assert.Equal((22, 1), (first.Active, first.Archived));
        Assert.Equal(20, first.Rows.Count);
        Assert.Equal(2, second.Rows.Count);
        ProjectDocumentRow[] rows = [.. first.Rows, .. second.Rows];
        ProjectDocumentRow opened = Assert.Single(rows, row => row.Title == "Open");
        Assert.Equal((2, true, false, false), (opened.RevisionNumber, opened.ReviewOpen, opened.ReadOnly, opened.Archived));
        ProjectDocumentRow frozenRow = Assert.Single(rows, row => row.Title == "Frozen");
        Assert.Equal((true, false), (frozenRow.ReadOnly, frozenRow.ReviewOpen));
        Assert.All(rows.Where(row => row.Title.StartsWith("Filler", StringComparison.Ordinal)), row =>
            Assert.Equal((false, false, false), (row.ReviewOpen, row.ReadOnly, row.Archived)));
        ProjectDocumentRow shelvedRow = Assert.Single(archived.Rows);
        Assert.Equal(("Shelved", true, true), (shelvedRow.Title, shelvedRow.ReviewOpen, shelvedRow.Archived));

        Assert.Equal((1, 1), (first.ReviewOpen, first.ReadOnly));
        ProjectDocumentListing reviewOpen = await pages.PageAsync(open.Project, ProjectDocumentTab.ReviewOpen, 1, null, null, CancellationToken.None);
        Assert.Equal("Open", Assert.Single(reviewOpen.Rows).Title);
        ProjectDocumentListing readOnly = await pages.PageAsync(open.Project, ProjectDocumentTab.ReadOnly, 1, null, null, CancellationToken.None);
        Assert.Equal("Frozen", Assert.Single(readOnly.Rows).Title);

        ProjectDocumentListing filtered = await pages.PageAsync(open.Project, ProjectDocumentTab.Active, 1, "filler 1", null, CancellationToken.None);
        Assert.Equal(11, filtered.Active);
        Assert.Equal(0, filtered.Archived);
        Assert.All(filtered.Rows, row => Assert.StartsWith("Filler 1", row.Title, StringComparison.Ordinal));
        Assert.Equal(11, filtered.Rows.Count);
        Assert.Equal(22, await pages.CountAsync(open.Project, CancellationToken.None));
    }

    [Fact]
    public async Task AFolderListsItsOwnDocumentsAndArchivedOnesLeaveIt()
    {
        string connectionString = $"Data Source=file:document-folders-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IFolders folders = host.GetRequiredService<IFolders>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-document-folders-" + Guid.NewGuid().ToString("N"));
        DocumentSubmitOutcome.Created top = await Submit(documents, folder, "Top", null);
        DocumentSubmitOutcome.Created filed = await Submit(documents, folder, "Filed", null);
        DocumentSubmitOutcome.Created shelved = await Submit(documents, folder, "Shelved", null);
        FolderId audits = Assert.IsType<FolderChange.Created>(
            await folders.CreateAsync(top.Project, null, "Audits", CancellationToken.None)).FolderId;
        await folders.MoveDocumentAsync(filed.Document, audits, CancellationToken.None);
        await folders.MoveDocumentAsync(shelved.Document, audits, CancellationToken.None);
        await documents.ArchiveAsync(shelved.Document, CancellationToken.None);
        await Open(host.GetRequiredService<IReviews>(), filed.Revision.Value);
        SqliteProjectDocumentPages pages = new(connectionString);

        ProjectDocumentListing root = await pages.PageAsync(top.Project, ProjectDocumentTab.Active, 1, null, null, CancellationToken.None);
        ProjectDocumentListing inside = await pages.PageAsync(top.Project, ProjectDocumentTab.Active, 1, null, audits.Value, CancellationToken.None);
        ProjectDocumentListing archived = await pages.PageAsync(top.Project, ProjectDocumentTab.Archived, 1, null, audits.Value, CancellationToken.None);

        Assert.Equal(("Top", 1, 1), (Assert.Single(root.Rows).Title, root.Active, root.Archived));
        Assert.Equal(("Filed", 1, 1, 0), (Assert.Single(inside.Rows).Title, inside.Active, inside.Archived, root.ReviewOpen));
        Assert.Equal(1, inside.ReviewOpen);
        Assert.Equal("Shelved", Assert.Single(archived.Rows).Title);
        Assert.Equal(2, await pages.CountAsync(top.Project, CancellationToken.None));
    }

    [Fact]
    public async Task TheTitleFilterIgnoresCaseBeyondAscii()
    {
        string connectionString = $"Data Source=file:document-fold-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddPlans(new PlansSettings(connectionString, []));
        services.AddReviews(new ReviewsSettings(connectionString));
        await using ServiceProvider host = services.BuildServiceProvider();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        await host.GetRequiredService<IReviews>().PendingAsync(CancellationToken.None);
        string folder = Path.Combine(Path.GetTempPath(), "annotate-document-fold-" + Guid.NewGuid().ToString("N"));
        DocumentSubmitOutcome.Created overview = await Submit(documents, folder, "Übersicht der Speicher", null);
        await Submit(documents, folder, "Other", null);
        SqliteProjectDocumentPages pages = new(connectionString);

        ProjectDocumentListing lower = await pages.PageAsync(overview.Project, ProjectDocumentTab.Active, 1, "übersicht", null, CancellationToken.None);
        ProjectDocumentListing upper = await pages.PageAsync(overview.Project, ProjectDocumentTab.Active, 1, "SPEICHER", null, CancellationToken.None);

        Assert.Equal(("Übersicht der Speicher", 1), (Assert.Single(lower.Rows).Title, lower.Active));
        Assert.Equal("Übersicht der Speicher", Assert.Single(upper.Rows).Title);
    }

    private static async Task Open(IReviews reviews, string revision) =>
        Assert.IsType<OpenOutcome.Opened>(
            await reviews.OpenAsync(new ReviewRevisionId(revision), "# Document\n", CancellationToken.None));

    private static async Task<DocumentSubmitOutcome.Created> Submit(
        IDocuments documents, string folder, string title, string? parent)
    {
        DocumentSubmitOutcome outcome = await documents.SubmitAsync(
            new SubmitDocument("# " + title + "\n", null, folder, null, parent, "Cursor", "Grok 4.7"),
            CancellationToken.None);
        return Assert.IsType<DocumentSubmitOutcome.Created>(outcome);
    }
}