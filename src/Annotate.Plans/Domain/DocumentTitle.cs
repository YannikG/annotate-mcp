using System.Text.RegularExpressions;

namespace Annotate.Plans.Domain;

/// <summary>
/// A title the agent names for a document. It names the topic and stays across revisions,
/// so a title that names a revision ("Rev. 3", "Revision 2", "v3", "Version 2") is refused.
/// </summary>
internal static partial class DocumentTitle
{
    public const string NamesARevision = "Title names a revision. Name the topic and leave the revision number out.";

    public static string? Explicit(string? title) =>
        string.IsNullOrWhiteSpace(title) ? null : title.Trim();

    public static string? Reject(string? title)
    {
        if (title is null)
        {
            return null;
        }

        if (title.Length > PlanTitle.MaxLength)
        {
            return "Title exceeds 300 characters.";
        }

        return RevisionNumber().IsMatch(title) ? NamesARevision : null;
    }

    [GeneratedRegex(@"\b(?:rev(?:ision)?\.?|version|v)\s*\d+\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RevisionNumber();
}