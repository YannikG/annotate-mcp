using Annotate.Plans.Application;
using Annotate.Web.Components.Ui;

namespace Annotate.Web.Components.Folders;

/// <summary>Names and choices for a project's folders. The empty value is the top of the document library.</summary>
public static class FolderPaths
{
    public const string Top = "";

    public const string TopLabel = "Documents";

    /// <summary>The folders from the top down to <paramref name="folder"/>, both ends included; empty for the top.</summary>
    public static IReadOnlyList<FolderSummary> Trail(IReadOnlyList<FolderSummary> folders, string? folder)
    {
        Dictionary<string, FolderSummary> byId = folders.ToDictionary(item => item.FolderId.Value, StringComparer.Ordinal);
        List<FolderSummary> trail = [];
        string? current = folder;
        while (current is not null && byId.TryGetValue(current, out FolderSummary? found) && trail.Count <= folders.Count)
        {
            trail.Insert(0, found);
            current = found.ParentId?.Value;
        }

        return trail;
    }

    public static string Label(IReadOnlyList<FolderSummary> folders, string? folder) =>
        string.Join(" / ", [TopLabel, .. Trail(folders, folder).Select(item => item.Name)]);

    /// <summary>The child folders of <paramref name="parent"/>, by name.</summary>
    public static IReadOnlyList<FolderSummary> Children(IReadOnlyList<FolderSummary> folders, string? parent) =>
        folders
            .Where(item => item.ParentId?.Value == parent)
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

    /// <summary>Every place a document or folder can go, top first. <paramref name="without"/> and the folders inside it are left out.</summary>
    public static IReadOnlyList<SelectOption> Options(IReadOnlyList<FolderSummary> folders, string? without = null) =>
        [
            new SelectOption(Top, TopLabel),
            .. folders
                .Where(item => without is null || Trail(folders, item.FolderId.Value).All(step => step.FolderId.Value != without))
                .Select(item => new SelectOption(item.FolderId.Value, Label(folders, item.FolderId.Value)))
                .OrderBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase),
        ];

    public static FolderId? Id(string? value) => string.IsNullOrEmpty(value) ? null : new FolderId(value);

    public static string Href(string projectId, string? folder) =>
        string.IsNullOrEmpty(folder)
            ? $"/projects/{projectId}/documents"
            : $"/projects/{projectId}/documents?folder={Uri.EscapeDataString(folder)}";
}