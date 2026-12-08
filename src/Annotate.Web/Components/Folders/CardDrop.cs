using Annotate.Plans.Application;

namespace Annotate.Web.Components.Folders;

/// <summary>
/// A document or folder card moved to <paramref name="Target"/>, by drag and drop or the move picker.
/// Exactly one of <paramref name="DocumentId"/> and <paramref name="Folder"/> is set; an empty target is the top of the library.
/// </summary>
public sealed record CardDrop(string Target, string? DocumentId = null, FolderSummary? Folder = null);