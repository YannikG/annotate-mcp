using Annotate.Plans.Application;

namespace Annotate.Web.Tests;

internal sealed class FakeFolders : IFolders
{
    public List<FolderSummary> All { get; } = [];

    public List<string> Calls { get; } = [];

    public Func<FolderId, FolderDeletion, FolderChange>? Delete { get; set; }

    public Func<DocumentId, FolderId?, FolderChange>? MoveDocument { get; set; }

    public Task<IReadOnlyList<FolderSummary>> FoldersAsync(ProjectId project, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FolderSummary>>(All.ToArray());

    public Task<FolderChange> CreateAsync(ProjectId project, FolderId? parent, string name, CancellationToken cancellationToken)
    {
        Calls.Add($"create {parent?.Value ?? "top"} {name}");
        FolderId id = new("folder-" + (All.Count + 1));
        All.Add(new FolderSummary(id, parent, name.Trim()));
        return Task.FromResult<FolderChange>(new FolderChange.Created(id));
    }

    public Task<FolderChange> RenameAsync(FolderId id, string name, CancellationToken cancellationToken)
    {
        Calls.Add($"rename {id.Value} {name}");
        return Task.FromResult<FolderChange>(new FolderChange.Done([]));
    }

    public Task<FolderChange> MoveAsync(FolderId id, FolderId? parent, CancellationToken cancellationToken)
    {
        Calls.Add($"move {id.Value} {parent?.Value ?? "top"}");
        return Task.FromResult<FolderChange>(new FolderChange.Done([]));
    }

    public Task<FolderChange> MoveDocumentAsync(DocumentId document, FolderId? folder, CancellationToken cancellationToken)
    {
        Calls.Add($"file {document.Value} {folder?.Value ?? "top"}");
        return Task.FromResult(MoveDocument?.Invoke(document, folder) ?? new FolderChange.Done([]));
    }

    public Task<FolderChange> DeleteAsync(FolderId id, FolderDeletion deletion, CancellationToken cancellationToken)
    {
        Calls.Add($"delete {id.Value} {deletion}");
        return Task.FromResult(Delete?.Invoke(id, deletion) ?? new FolderChange.Done([]));
    }
}