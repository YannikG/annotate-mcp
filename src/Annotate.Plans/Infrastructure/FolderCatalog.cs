using Annotate.Plans.Application;
using Annotate.Plans.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Annotate.Plans.Infrastructure;

internal sealed class FolderCatalog(IDbContextFactory<PlansDbContext> contexts, ImageStore images) : IFolders
{
    private const string NotFound = "Folder was not found.";

    private const string Taken = "A folder with this name already exists here.";

    private const string IntoDeleted = "Contents cannot move into the folder being deleted.";

    public async Task<IReadOnlyList<FolderSummary>> FoldersAsync(ProjectId project, CancellationToken cancellationToken)
    {
        await using PlansDbContext db = await Open(cancellationToken);
        return (await Load(db, project.Value, cancellationToken))
            .Select(folder => new FolderSummary(new FolderId(folder.Id), Id(folder.ParentId), folder.Name))
            .ToArray();
    }

    public async Task<FolderChange> CreateAsync(
        ProjectId project,
        FolderId? parent,
        string name,
        CancellationToken cancellationToken)
    {
        string clean = FolderName.Clean(name);
        if (FolderName.Reject(clean) is string error)
        {
            return new FolderChange.Refused(error);
        }

        await using PlansDbContext db = await Open(cancellationToken);
        if (!await db.Projects.AnyAsync(item => item.Id == project.Value, cancellationToken))
        {
            return new FolderChange.Refused("Project was not found.");
        }

        List<Folder> folders = await Load(db, project.Value, cancellationToken);
        if (parent is FolderId parentId && folders.All(folder => folder.Id != parentId.Value))
        {
            return new FolderChange.Refused(NotFound);
        }

        if (Clashes(folders, parent?.Value, clean, []))
        {
            return new FolderChange.Refused(Taken);
        }

        Folder created = new(Guid.NewGuid().ToString(), project.Value, parent?.Value, clean);
        db.Add(created);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (PlansDatabase.IsUniqueViolation(exception))
        {
            // Another writer added the same name since the check above: that folder is the one asked for.
            db.ChangeTracker.Clear();
            Folder raced = (await Load(db, project.Value, cancellationToken)).Single(folder =>
                folder.ParentId == parent?.Value && FolderName.Same(folder.Name, clean));
            return new FolderChange.Created(new FolderId(raced.Id));
        }

        return new FolderChange.Created(new FolderId(created.Id));
    }

    public async Task<FolderChange> RenameAsync(FolderId id, string name, CancellationToken cancellationToken)
    {
        string clean = FolderName.Clean(name);
        if (FolderName.Reject(clean) is string error)
        {
            return new FolderChange.Refused(error);
        }

        await using PlansDbContext db = await Open(cancellationToken);
        Folder? folder = await db.Folders.SingleOrDefaultAsync(item => item.Id == id.Value, cancellationToken);
        if (folder is null)
        {
            return new FolderChange.Refused(NotFound);
        }

        List<Folder> folders = await Load(db, folder.ProjectId, cancellationToken);
        if (Clashes(folders, folder.ParentId, clean, [folder.Id]))
        {
            return new FolderChange.Refused(Taken);
        }

        folder.Rename(clean);
        return await SaveOrTaken(db, cancellationToken);
    }

    public async Task<FolderChange> MoveAsync(FolderId id, FolderId? parent, CancellationToken cancellationToken)
    {
        await using PlansDbContext db = await Open(cancellationToken);
        Folder? folder = await db.Folders.SingleOrDefaultAsync(item => item.Id == id.Value, cancellationToken);
        if (folder is null)
        {
            return new FolderChange.Refused(NotFound);
        }

        List<Folder> folders = await Load(db, folder.ProjectId, cancellationToken);
        if (parent is FolderId parentId && folders.All(item => item.Id != parentId.Value))
        {
            return new FolderChange.Refused(NotFound);
        }

        if (Tree(folders).RejectMove(folder.Id, parent?.Value) is string cycle)
        {
            return new FolderChange.Refused(cycle);
        }

        if (Clashes(folders, parent?.Value, folder.Name, [folder.Id]))
        {
            return new FolderChange.Refused(Taken);
        }

        folder.MoveTo(parent?.Value);
        return await SaveOrTaken(db, cancellationToken);
    }

    public async Task<FolderChange> MoveDocumentAsync(
        DocumentId document,
        FolderId? folder,
        CancellationToken cancellationToken)
    {
        await using PlansDbContext db = await Open(cancellationToken);
        Document? found = await db.Documents.SingleOrDefaultAsync(item => item.Id == document.Value, cancellationToken);
        if (found is null)
        {
            return new FolderChange.Refused("Document was not found.");
        }

        if (folder is FolderId target && !await db.Folders.AnyAsync(
            item => item.Id == target.Value && item.ProjectId == found.ProjectId,
            cancellationToken))
        {
            return new FolderChange.Refused(NotFound);
        }

        found.File(folder?.Value);
        await db.SaveChangesAsync(cancellationToken);
        return new FolderChange.Done([]);
    }

    public async Task<FolderChange> DeleteAsync(
        FolderId id,
        FolderDeletion deletion,
        CancellationToken cancellationToken)
    {
        await using PlansDbContext db = await Open(cancellationToken);
        Folder? folder = await db.Folders.SingleOrDefaultAsync(item => item.Id == id.Value, cancellationToken);
        if (folder is null)
        {
            return new FolderChange.Refused(NotFound);
        }

        List<Folder> folders = await Load(db, folder.ProjectId, cancellationToken);
        return deletion switch
        {
            FolderDeletion.MoveContents move => await MoveOut(db, folder, folders, move.Target?.Value, cancellationToken),
            FolderDeletion.DeleteContents => await DeleteAll(db, folder, folders, cancellationToken),
            _ => await DeleteEmpty(db, folder, folders, cancellationToken),
        };
    }

    /// <summary>
    /// Files a new document under <paramref name="names"/>, adding the folders that are missing. Names match existing
    /// folders ignoring case. Returns the refusal for a bad name, or the last folder's id. Nothing is saved here.
    /// </summary>
    internal static async Task<(string? FolderId, string? Error)> FileAsync(
        PlansDbContext db,
        string projectId,
        IReadOnlyList<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Select(FolderName.Reject).FirstOrDefault(error => error is not null) is string error)
        {
            return (null, error);
        }

        List<Folder> folders = await Load(db, projectId, cancellationToken);
        string? parent = null;
        foreach (string name in names)
        {
            Folder? existing = folders.FirstOrDefault(folder =>
                folder.ParentId == parent && FolderName.Same(folder.Name, name));
            if (existing is null)
            {
                existing = new Folder(Guid.NewGuid().ToString(), projectId, parent, name);
                db.Add(existing);
                folders.Add(existing);
            }

            parent = existing.Id;
        }

        return (parent, null);
    }

    private static async Task<FolderChange> DeleteEmpty(
        PlansDbContext db,
        Folder folder,
        List<Folder> folders,
        CancellationToken cancellationToken)
    {
        List<Document> documents = await Filed(db, [folder.Id], cancellationToken);
        if (folders.Any(item => item.ParentId == folder.Id) || documents.Any(document => document.ArchivedAt is null))
        {
            return new FolderChange.NotEmpty();
        }

        foreach (Document archived in documents)
        {
            archived.File(null);
        }

        db.Folders.Remove(folder);
        await db.SaveChangesAsync(cancellationToken);
        return new FolderChange.Done([]);
    }

    private static async Task<FolderChange> MoveOut(
        PlansDbContext db,
        Folder folder,
        List<Folder> folders,
        string? target,
        CancellationToken cancellationToken)
    {
        FolderTree tree = Tree(folders);
        if (target is not null && !tree.Contains(target))
        {
            return new FolderChange.Refused(NotFound);
        }

        if (target is not null && tree.Within(target, folder.Id))
        {
            return new FolderChange.Refused(IntoDeleted);
        }

        List<Folder> children = folders.Where(item => item.ParentId == folder.Id).ToList();
        string[] leaving = [folder.Id, .. children.Select(child => child.Id)];
        if (children.Any(child => Clashes(folders, target, child.Name, leaving)))
        {
            return new FolderChange.Refused(Taken);
        }

        // A child may share the folder's name and move up beside it before the folder row goes. The folder gives up
        // its name first, in the same transaction, so the unique sibling index never sees both.
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        folder.Rename(folder.Id);
        await db.SaveChangesAsync(cancellationToken);
        foreach (Folder child in children)
        {
            child.MoveTo(target);
        }

        foreach (Document document in await Filed(db, [folder.Id], cancellationToken))
        {
            document.File(target);
        }

        db.Folders.Remove(folder);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new FolderChange.Done([]);
    }

    private async Task<FolderChange> DeleteAll(
        PlansDbContext db,
        Folder folder,
        List<Folder> folders,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> subtree = Tree(folders).Subtree(folder.Id);
        List<Document> documents = await Filed(db, subtree, cancellationToken);
        foreach (Document archived in documents.Where(document => document.ArchivedAt is not null))
        {
            archived.File(null);
        }

        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        DocumentRemoval.Staged staged = await DocumentRemoval.StageAsync(
            db,
            documents.Where(document => document.ArchivedAt is null).Select(document => document.Id).ToArray(),
            cancellationToken);
        db.Folders.RemoveRange(folders.Where(item => subtree.Contains(item.Id)));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await images.ReleaseAsync(staged.Hashes.ToArray(), cancellationToken);
        return new FolderChange.Done(staged.RevisionIds);
    }

    // A concurrent writer can take the name after the check; the unique index then refuses the save.
    private static async Task<FolderChange> SaveOrTaken(PlansDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new FolderChange.Done([]);
        }
        catch (DbUpdateException exception) when (PlansDatabase.IsUniqueViolation(exception))
        {
            return new FolderChange.Refused(Taken);
        }
    }

    private static bool Clashes(List<Folder> folders, string? parent, string name, IReadOnlyCollection<string> except) =>
        folders.Any(folder =>
            folder.ParentId == parent && !except.Contains(folder.Id) && FolderName.Same(folder.Name, name));

    private static FolderTree Tree(List<Folder> folders) =>
        new(folders.ToDictionary(folder => folder.Id, folder => folder.ParentId, StringComparer.Ordinal));

    private static async Task<List<Folder>> Load(PlansDbContext db, string projectId, CancellationToken cancellationToken) =>
        await db.Folders.Where(folder => folder.ProjectId == projectId).ToListAsync(cancellationToken);

    private static async Task<List<Document>> Filed(
        PlansDbContext db,
        IReadOnlyList<string> folderIds,
        CancellationToken cancellationToken)
    {
        string[] ids = folderIds.ToArray();
        return await db.Documents
            .Where(document => document.FolderId != null && ids.Contains(document.FolderId))
            .ToListAsync(cancellationToken);
    }

    private static FolderId? Id(string? value) => value is null ? null : new FolderId(value);

    private async Task<PlansDbContext> Open(CancellationToken cancellationToken)
    {
        PlansDbContext db = await contexts.CreateDbContextAsync(cancellationToken);
        await PlansDatabase.EnsureMigratedAsync(db, cancellationToken);
        return db;
    }
}