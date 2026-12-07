using Annotate.Plans.Application;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class FolderIntegrityTests
{
    [Fact]
    public async Task TheDatabaseKeepsSiblingNamesUniqueIgnoringCase()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IFolders folders = host.GetRequiredService<IFolders>();
        DocumentSubmitOutcome.Created document = await Submit(host, Folder(), null);
        FolderId audits = Created(await folders.CreateAsync(document.Project, null, "Audits", CancellationToken.None));
        Created(await folders.CreateAsync(document.Project, audits, "2026", CancellationToken.None));
        await using SqliteConnection connection = new(open.ConnectionString);
        await connection.OpenAsync();

        Assert.Throws<SqliteException>(() => Insert(connection, document.Project.Value, null, "AUDITS"));
        Assert.Throws<SqliteException>(() => Insert(connection, document.Project.Value, audits.Value, "2026"));
        Insert(connection, document.Project.Value, audits.Value, "audits");
    }

    [Fact]
    public async Task DocumentsFiledAtOnceShareOneFolder()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        string folder = Folder();
        DocumentSubmitOutcome.Created first = await Submit(host, folder, null);

        DocumentSubmitOutcome.Created[] filed = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(index => Task.Run(() => Submit(host, folder, index % 2 == 0 ? "Audits/2026" : "audits/2026"))));

        IReadOnlyList<FolderSummary> folders = await host.GetRequiredService<IFolders>()
            .FoldersAsync(first.Project, CancellationToken.None);
        Assert.Equal(2, folders.Count);
        FolderSummary year = Assert.Single(folders, item => item.Name == "2026");
        IDocuments documents = host.GetRequiredService<IDocuments>();
        foreach (DocumentSubmitOutcome.Created created in filed)
        {
            Assert.Equal(year.FolderId, (await documents.DocumentAsync(created.Document, CancellationToken.None))!.FolderId);
        }
    }

    [Fact]
    public async Task FoldersCreatedAtOnceResolveToOne()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IFolders folders = host.GetRequiredService<IFolders>();
        DocumentSubmitOutcome.Created document = await Submit(host, Folder(), null);
        FolderId parent = Created(await folders.CreateAsync(document.Project, null, "Parent", CancellationToken.None));

        FolderChange[] changes = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Task.Run(() =>
            folders.CreateAsync(document.Project, parent, index % 2 == 0 ? "Audits" : "audits", CancellationToken.None))));

        FolderSummary audits = Assert.Single(
            await folders.FoldersAsync(document.Project, CancellationToken.None),
            folder => folder.ParentId == parent);
        Assert.All(changes, change =>
        {
            if (change is FolderChange.Refused refused)
            {
                Assert.Equal("A folder with this name already exists here.", refused.Error);
            }
            else
            {
                Assert.Equal(audits.FolderId, Created(change));
            }
        });
    }

    [Fact]
    public async Task DeletingAFolderMovesAChildWithItsOwnNameUpInItsPlace()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IFolders folders = host.GetRequiredService<IFolders>();
        DocumentSubmitOutcome.Created document = await Submit(host, Folder(), null);
        FolderId parent = Created(await folders.CreateAsync(document.Project, null, "Parent", CancellationToken.None));
        FolderId audits = Created(await folders.CreateAsync(document.Project, parent, "Audits", CancellationToken.None));
        FolderId inner = Created(await folders.CreateAsync(document.Project, audits, "audits", CancellationToken.None));

        Assert.IsType<FolderChange.Done>(await folders.DeleteAsync(
            audits, new FolderDeletion.MoveContents(parent), CancellationToken.None));

        Assert.Contains(
            new FolderSummary(inner, parent, "audits"),
            await folders.FoldersAsync(document.Project, CancellationToken.None));
    }

    // The forced failure comes from a trigger on the last statement of the delete. The parent links of the revisions
    // are detached in an earlier save, so they stay only when both saves share one transaction.
    [Fact]
    public async Task AFailedDocumentDeleteLeavesItsRevisionsLinked()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        string folder = Folder();
        DocumentSubmitOutcome.Created first = await Submit(host, folder, null);
        DocumentSubmitOutcome.Created second = await Submit(host, folder, null, first.Revision.Value);
        await using SqliteConnection connection = new(open.ConnectionString);
        await connection.OpenAsync();
        Execute(connection, "CREATE TRIGGER refuse_delete BEFORE DELETE ON documents BEGIN SELECT RAISE(ABORT, 'forced'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() => documents.DeleteAsync(first.Document, CancellationToken.None));

        Assert.Equal(
            first.Revision.Value,
            (await documents.RevisionAsync(second.Revision, CancellationToken.None))!.ParentRevisionId);
    }

    [Fact]
    public async Task AFailedFolderDeleteLeavesItsDocumentsWhole()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IFolders folders = host.GetRequiredService<IFolders>();
        string folder = Folder();
        DocumentSubmitOutcome.Created first = await Submit(host, folder, "Audits");
        DocumentSubmitOutcome.Created second = await Submit(host, folder, null, first.Revision.Value);
        FolderId audits = (await documents.DocumentAsync(first.Document, CancellationToken.None))!.FolderId!.Value;
        await using SqliteConnection connection = new(open.ConnectionString);
        await connection.OpenAsync();
        Execute(connection, "CREATE TRIGGER refuse_delete BEFORE DELETE ON folders BEGIN SELECT RAISE(ABORT, 'forced'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() =>
            folders.DeleteAsync(audits, new FolderDeletion.DeleteContents(), CancellationToken.None));

        Assert.Equal(2, (await documents.DocumentAsync(first.Document, CancellationToken.None))!.Revisions.Count);
        Assert.Equal(
            first.Revision.Value,
            (await documents.RevisionAsync(second.Revision, CancellationToken.None))!.ParentRevisionId);
    }

    private static FolderId Created(FolderChange change) => Assert.IsType<FolderChange.Created>(change).FolderId;

    private static string Folder() => Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

    private static async Task<DocumentSubmitOutcome.Created> Submit(
        ServiceProvider host, string folder, string? path, string? parent = null) =>
        Assert.IsType<DocumentSubmitOutcome.Created>(await host.GetRequiredService<IDocuments>().SubmitAsync(
            new SubmitDocument("# Audit\n\n" + Guid.NewGuid() + "\n", null, folder, null, parent, "Cursor", "claude-opus-4", Folder: path),
            CancellationToken.None));

    private static void Insert(SqliteConnection connection, string project, string? parent, string name)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "INSERT INTO folders (id, project_id, parent_id, name) VALUES ($id, $project, $parent, $name)";
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$project", project);
        command.Parameters.AddWithValue("$parent", (object?)parent ?? DBNull.Value);
        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}