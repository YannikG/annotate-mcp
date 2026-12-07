using Annotate.Plans.Application;

namespace Annotate.Web.Components.Folders;

public enum FolderAction
{
    Create,
    Rename,
    Move,
    Delete,
}

/// <summary>A folder action someone chose. <paramref name="Folder"/> is null for Create, which adds to the folder on screen.</summary>
public sealed record FolderRequest(FolderAction Action, FolderSummary? Folder);