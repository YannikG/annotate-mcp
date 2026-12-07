namespace Annotate.Plans.Application;

/// <summary>
/// Folders in a project's document library. A folder holds documents and child folders; plans never sit in one.
/// Every folder named in a call must belong to the same project as the folder or document it acts on.
/// </summary>
public interface IFolders
{
    /// <summary>Every folder of the project, in no particular order. A null parent is a top folder.</summary>
    Task<IReadOnlyList<FolderSummary>> FoldersAsync(ProjectId project, CancellationToken cancellationToken);

    /// <summary>Adds a folder under <paramref name="parent"/>, or at the top when it is null. Sibling names are unique, ignoring case.</summary>
    Task<FolderChange> CreateAsync(ProjectId project, FolderId? parent, string name, CancellationToken cancellationToken);

    Task<FolderChange> RenameAsync(FolderId id, string name, CancellationToken cancellationToken);

    /// <summary>Moves a folder under <paramref name="parent"/>, or to the top. A folder never moves under itself or a folder inside it.</summary>
    Task<FolderChange> MoveAsync(FolderId id, FolderId? parent, CancellationToken cancellationToken);

    /// <summary>Files a document in <paramref name="folder"/>, or at the top of the library when it is null.</summary>
    Task<FolderChange> MoveDocumentAsync(DocumentId document, FolderId? folder, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a folder. <see cref="FolderDeletion.OnlyIfEmpty"/> returns <see cref="FolderChange.NotEmpty"/> and changes nothing
    /// while the folder holds a child folder or a document that is not archived. Archived documents are never deleted here:
    /// they move with the contents, or go to the top of the library.
    /// </summary>
    Task<FolderChange> DeleteAsync(FolderId id, FolderDeletion deletion, CancellationToken cancellationToken);
}

public sealed record FolderSummary(FolderId FolderId, FolderId? ParentId, string Name);

public abstract record FolderDeletion
{
    private FolderDeletion()
    {
    }

    public sealed record OnlyIfEmpty : FolderDeletion;

    /// <summary>Deletes the child folders and their documents, recursively, with the folder.</summary>
    public sealed record DeleteContents : FolderDeletion;

    /// <summary>Moves the child folders and documents to <paramref name="Target"/>, or to the top when it is null.</summary>
    public sealed record MoveContents(FolderId? Target) : FolderDeletion;
}

public abstract record FolderChange
{
    private FolderChange()
    {
    }

    /// <summary><paramref name="RevisionIds"/> lists the revisions of deleted documents, so their reviews can go too.</summary>
    public sealed record Done(IReadOnlyList<string> RevisionIds) : FolderChange;

    public sealed record Created(FolderId FolderId) : FolderChange;

    public sealed record NotEmpty : FolderChange;

    public sealed record Refused(string Error) : FolderChange;
}