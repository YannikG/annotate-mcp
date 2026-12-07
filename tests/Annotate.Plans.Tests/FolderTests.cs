using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class FolderTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x07];

    [Fact]
    public async Task FoldersAreCreatedRenamedAndKeepSiblingNamesUnique()
    {
        await using Library library = await Library.Open();
        ProjectId project = (await library.Submit("# Audit\n")).Project;
        FolderId audits = await library.Create(project, null, "  Audits ");
        FolderId year = await library.Create(project, audits, "2026");

        Assert.Equal("A folder with this name already exists here.", Refused(
            await library.Folders.CreateAsync(project, null, "audits", CancellationToken.None)));
        Assert.Equal("Folder name is required.", Refused(
            await library.Folders.CreateAsync(project, null, "   ", CancellationToken.None)));
        Assert.Equal("Folder name cannot contain /.", Refused(
            await library.Folders.CreateAsync(project, null, "a/b", CancellationToken.None)));
        Assert.IsType<FolderChange.Created>(await library.Folders.CreateAsync(project, year, "Audits", CancellationToken.None));

        Assert.IsType<FolderChange.Done>(await library.Folders.RenameAsync(year, "2027", CancellationToken.None));
        Assert.Equal("Folder name is required.", Refused(await library.Folders.RenameAsync(year, "", CancellationToken.None)));

        IReadOnlyList<FolderSummary> folders = await library.Folders.FoldersAsync(project, CancellationToken.None);
        Assert.Equal(3, folders.Count);
        Assert.Contains(new FolderSummary(audits, null, "Audits"), folders);
        Assert.Contains(new FolderSummary(year, audits, "2027"), folders);
    }

    [Fact]
    public async Task AFolderNeverMovesUnderItselfOrAFolderInsideIt()
    {
        await using Library library = await Library.Open();
        ProjectId project = (await library.Submit("# Audit\n")).Project;
        FolderId top = await library.Create(project, null, "Top");
        FolderId middle = await library.Create(project, top, "Middle");
        FolderId bottom = await library.Create(project, middle, "Bottom");
        const string cycle = "A folder cannot move into itself or a folder inside it.";

        Assert.Equal(cycle, Refused(await library.Folders.MoveAsync(top, top, CancellationToken.None)));
        Assert.Equal(cycle, Refused(await library.Folders.MoveAsync(top, middle, CancellationToken.None)));
        Assert.Equal(cycle, Refused(await library.Folders.MoveAsync(top, bottom, CancellationToken.None)));

        Assert.IsType<FolderChange.Done>(await library.Folders.MoveAsync(bottom, null, CancellationToken.None));
        Assert.IsType<FolderChange.Done>(await library.Folders.MoveAsync(top, bottom, CancellationToken.None));

        IReadOnlyList<FolderSummary> folders = await library.Folders.FoldersAsync(project, CancellationToken.None);
        Assert.Contains(new FolderSummary(bottom, null, "Bottom"), folders);
        Assert.Contains(new FolderSummary(top, bottom, "Top"), folders);
        Assert.Contains(new FolderSummary(middle, top, "Middle"), folders);
    }

    [Fact]
    public async Task AFolderFromAnotherProjectIsRefused()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created document = await library.Submit("# Audit\n");
        ProjectId other = (await library.Submit("# Other\n", folder: Library.NewProjectFolder())).Project;
        FolderId mine = await library.Create(document.Project, null, "Mine");
        FolderId theirs = await library.Create(other, null, "Theirs");

        Assert.Equal("Folder was not found.", Refused(
            await library.Folders.MoveDocumentAsync(document.Document, theirs, CancellationToken.None)));
        Assert.Equal("Folder was not found.", Refused(
            await library.Folders.MoveAsync(mine, theirs, CancellationToken.None)));
        Assert.Equal("Folder was not found.", Refused(
            await library.Folders.CreateAsync(document.Project, theirs, "Child", CancellationToken.None)));
        Assert.Equal("Folder was not found.", Refused(
            await library.Folders.DeleteAsync(mine, new FolderDeletion.MoveContents(theirs), CancellationToken.None)));
    }

    [Fact]
    public async Task ADocumentMovesIntoAFolderAndBackToTheTop()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created document = await library.Submit("# Audit\n");
        FolderId audits = await library.Create(document.Project, null, "Audits");

        Assert.IsType<FolderChange.Done>(await library.Folders.MoveDocumentAsync(document.Document, audits, CancellationToken.None));
        Assert.Equal(audits, (await library.Documents.DocumentAsync(document.Document, CancellationToken.None))!.FolderId);

        Assert.IsType<FolderChange.Done>(await library.Folders.MoveDocumentAsync(document.Document, null, CancellationToken.None));
        Assert.Null((await library.Documents.DocumentAsync(document.Document, CancellationToken.None))!.FolderId);
    }

    [Fact]
    public async Task OnlyAnEmptyFolderIsDeletedWithoutAChoice()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created kept = await library.Submit("# Kept\n");
        DocumentSubmitOutcome.Created shelved = await library.Submit("# Shelved\n");
        FolderId full = await library.Create(kept.Project, null, "Full");
        FolderId child = await library.Create(kept.Project, null, "Parent");
        await library.Create(kept.Project, child, "Child");
        FolderId archivedOnly = await library.Create(kept.Project, null, "Archived only");
        FolderId empty = await library.Create(kept.Project, null, "Empty");
        await library.Folders.MoveDocumentAsync(kept.Document, full, CancellationToken.None);
        await library.Folders.MoveDocumentAsync(shelved.Document, archivedOnly, CancellationToken.None);
        await library.Documents.ArchiveAsync(shelved.Document, CancellationToken.None);
        FolderDeletion onlyIfEmpty = new FolderDeletion.OnlyIfEmpty();

        Assert.IsType<FolderChange.NotEmpty>(await library.Folders.DeleteAsync(full, onlyIfEmpty, CancellationToken.None));
        Assert.IsType<FolderChange.NotEmpty>(await library.Folders.DeleteAsync(child, onlyIfEmpty, CancellationToken.None));
        Assert.Equal(full, (await library.Documents.DocumentAsync(kept.Document, CancellationToken.None))!.FolderId);

        Assert.IsType<FolderChange.Done>(await library.Folders.DeleteAsync(empty, onlyIfEmpty, CancellationToken.None));
        Assert.IsType<FolderChange.Done>(await library.Folders.DeleteAsync(archivedOnly, onlyIfEmpty, CancellationToken.None));
        Assert.Null((await library.Documents.DocumentAsync(shelved.Document, CancellationToken.None))!.FolderId);
        Assert.Equal(
            ["Child", "Full", "Parent"],
            (await library.Folders.FoldersAsync(kept.Project, CancellationToken.None)).Select(folder => folder.Name).Order());
    }

    [Fact]
    public async Task DeletingContentsRemovesDocumentsImagesAndChildFoldersRecursively()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created outer = await library.Submit("# Outer\n");
        DocumentSubmitOutcome.Created inner = await library.Submit("# Inner\n");
        DocumentSubmitOutcome.Created shelved = await library.Submit("# Shelved\n");
        DocumentSubmitOutcome.Created elsewhere = await library.Submit("# Elsewhere\n");
        FolderId audits = await library.Create(outer.Project, null, "Audits");
        FolderId year = await library.Create(outer.Project, audits, "2026");
        FolderId other = await library.Create(outer.Project, null, "Other");
        await library.Folders.MoveDocumentAsync(outer.Document, audits, CancellationToken.None);
        await library.Folders.MoveDocumentAsync(inner.Document, year, CancellationToken.None);
        await library.Folders.MoveDocumentAsync(shelved.Document, year, CancellationToken.None);
        await library.Folders.MoveDocumentAsync(elsewhere.Document, other, CancellationToken.None);
        await library.Documents.ArchiveAsync(shelved.Document, CancellationToken.None);
        Assert.IsType<ImageOutcome.Stored>(await library.Images.AddAsync(
            new AddImage(Convert.ToBase64String(Png), "image/png", null, inner.Document.Value, null, false),
            CancellationToken.None));
        Assert.Equal(1, library.ImageFiles());

        FolderChange.Done done = Assert.IsType<FolderChange.Done>(
            await library.Folders.DeleteAsync(audits, new FolderDeletion.DeleteContents(), CancellationToken.None));

        Assert.Equal(new[] { outer.Revision.Value, inner.Revision.Value }.Order(), done.RevisionIds.Order());
        Assert.Null(await library.Documents.DocumentAsync(outer.Document, CancellationToken.None));
        Assert.Null(await library.Documents.DocumentAsync(inner.Document, CancellationToken.None));
        Assert.Equal(0, library.ImageFiles());
        Assert.Null((await library.Documents.DocumentAsync(shelved.Document, CancellationToken.None))!.FolderId);
        Assert.Equal(other, (await library.Documents.DocumentAsync(elsewhere.Document, CancellationToken.None))!.FolderId);
        Assert.Equal(other, Assert.Single(await library.Folders.FoldersAsync(outer.Project, CancellationToken.None)).FolderId);
    }

    [Fact]
    public async Task DeletingAFolderCanMoveItsContentsOutFirst()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created filed = await library.Submit("# Filed\n");
        DocumentSubmitOutcome.Created shelved = await library.Submit("# Shelved\n");
        FolderId audits = await library.Create(filed.Project, null, "Audits");
        FolderId year = await library.Create(filed.Project, audits, "2026");
        FolderId target = await library.Create(filed.Project, null, "Target");
        await library.Folders.MoveDocumentAsync(filed.Document, audits, CancellationToken.None);
        await library.Folders.MoveDocumentAsync(shelved.Document, audits, CancellationToken.None);
        await library.Documents.ArchiveAsync(shelved.Document, CancellationToken.None);

        Assert.Equal(
            "Contents cannot move into the folder being deleted.",
            Refused(await library.Folders.DeleteAsync(audits, new FolderDeletion.MoveContents(audits), CancellationToken.None)));
        Assert.Equal(
            "Contents cannot move into the folder being deleted.",
            Refused(await library.Folders.DeleteAsync(audits, new FolderDeletion.MoveContents(year), CancellationToken.None)));

        FolderChange.Done done = Assert.IsType<FolderChange.Done>(
            await library.Folders.DeleteAsync(audits, new FolderDeletion.MoveContents(target), CancellationToken.None));

        Assert.Empty(done.RevisionIds);
        Assert.Equal(target, (await library.Documents.DocumentAsync(filed.Document, CancellationToken.None))!.FolderId);
        Assert.Equal(target, (await library.Documents.DocumentAsync(shelved.Document, CancellationToken.None))!.FolderId);
        IReadOnlyList<FolderSummary> folders = await library.Folders.FoldersAsync(filed.Project, CancellationToken.None);
        Assert.Equal(2, folders.Count);
        Assert.Contains(new FolderSummary(year, target, "2026"), folders);

        FolderId clash = await library.Create(filed.Project, null, "2026");
        Assert.Equal("A folder with this name already exists here.", Refused(
            await library.Folders.DeleteAsync(target, new FolderDeletion.MoveContents(null), CancellationToken.None)));
        Assert.Contains(await library.Folders.FoldersAsync(filed.Project, CancellationToken.None), folder => folder.FolderId == clash);
    }

    [Fact]
    public async Task DeletingAProjectRemovesItsFolders()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created document = await library.Submit("# Audit\n");
        FolderId audits = await library.Create(document.Project, null, "Audits");
        await library.Create(document.Project, audits, "2026");
        await library.Folders.MoveDocumentAsync(document.Document, audits, CancellationToken.None);

        Assert.IsType<ProjectChange.Done>(await library.Plans.DeleteProjectAsync(document.Project, CancellationToken.None));

        Assert.Empty(await library.Folders.FoldersAsync(document.Project, CancellationToken.None));
        Assert.Null(await library.Documents.DocumentAsync(document.Document, CancellationToken.None));
    }

    [Fact]
    public async Task AFolderPathOnTheFirstRevisionFilesTheDocumentThere()
    {
        await using Library library = await Library.Open();
        DocumentSubmitOutcome.Created first = await library.Submit("# First\n", path: " Audits / 2026 ");
        DocumentSubmitOutcome.Created second = await library.Submit("# Second\n", path: "audits/2026");

        IReadOnlyList<FolderSummary> folders = await library.Folders.FoldersAsync(first.Project, CancellationToken.None);
        FolderSummary audits = Assert.Single(folders, folder => folder.ParentId is null);
        FolderSummary year = Assert.Single(folders, folder => folder.ParentId == audits.FolderId);
        Assert.Equal(("Audits", "2026", 2), (audits.Name, year.Name, folders.Count));
        Assert.Equal(year.FolderId, (await library.Documents.DocumentAsync(first.Document, CancellationToken.None))!.FolderId);
        Assert.Equal(year.FolderId, (await library.Documents.DocumentAsync(second.Document, CancellationToken.None))!.FolderId);

        await library.Folders.MoveDocumentAsync(first.Document, null, CancellationToken.None);
        DocumentSubmitOutcome.Created revised = await library.Submit("# First\n\nMore.\n", path: "Elsewhere", parent: first.Revision.Value);
        Assert.Equal(first.Document, revised.Document);
        Assert.Null((await library.Documents.DocumentAsync(first.Document, CancellationToken.None))!.FolderId);

        DocumentSubmitOutcome refused = await library.Documents.SubmitAsync(
            Library.Request("# Third\n", library.ProjectFolder, null, "New/" + new string('x', 101)),
            CancellationToken.None);
        Assert.Equal("Folder name is longer than 100 characters.", Assert.IsType<DocumentSubmitOutcome.Refused>(refused).Error);
        Assert.Equal(2, (await library.Folders.FoldersAsync(first.Project, CancellationToken.None)).Count);
    }

    private static string Refused(FolderChange change) => Assert.IsType<FolderChange.Refused>(change).Error;

    private sealed class Library : IAsyncDisposable
    {
        private readonly OpenPlans open;
        private readonly ServiceProvider host;

        private Library(OpenPlans open)
        {
            this.open = open;
            host = open.Plans();
        }

        public string ProjectFolder { get; } = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

        public IFolders Folders => host.GetRequiredService<IFolders>();

        public IDocuments Documents => host.GetRequiredService<IDocuments>();

        public IPlans Plans => host.GetRequiredService<IPlans>();

        public IImages Images => host.GetRequiredService<IImages>();

        public static async Task<Library> Open() => new(await OpenPlans.Open());

        public static string NewProjectFolder() => Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

        public async Task<DocumentSubmitOutcome.Created> Submit(
            string markdown,
            string? folder = null,
            string? path = null,
            string? parent = null) =>
            Assert.IsType<DocumentSubmitOutcome.Created>(
                await Documents.SubmitAsync(Request(markdown, folder ?? ProjectFolder, parent, path), CancellationToken.None));

        public async Task<FolderId> Create(ProjectId project, FolderId? parent, string name) =>
            Assert.IsType<FolderChange.Created>(await Folders.CreateAsync(project, parent, name, CancellationToken.None)).FolderId;

        public int ImageFiles()
        {
            string folder = Path.Combine(open.ImageDirectory, "images");
            return Directory.Exists(folder) ? Directory.GetFiles(folder).Length : 0;
        }

        public static SubmitDocument Request(string markdown, string folder, string? parent, string? path) =>
            new(markdown, null, folder, null, parent, "Cursor", "claude-opus-4", Folder: path);

        public async ValueTask DisposeAsync()
        {
            await host.DisposeAsync();
            await open.DisposeAsync();
        }
    }
}