using System.Text.RegularExpressions;

namespace Annotate.Plans.Domain;

/// <summary>
/// A title the agent names for a document. It names the topic and stays across revisions, so a title that names a
/// revision is refused: "rev" or "revision" with a number or roman numeral ("Rev. 3", "rev-3", "Revision #3",
/// "Revision II"), "draft" with a number ("Draft 2"), and "v3" or "Version 2" when it is the whole title, opens it,
/// or closes it ("v3: Audit", "Audit (v2)"). A version inside the title names the topic ("OAuth v2 migration").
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

    [GeneratedRegex(
        @"\brev(?:ision)?[\s.#-]*\d+\b"
            + @"|\brev(?:ision)?[\s.#-]+[ivx]+\b"
            + @"|\bdraft[\s.#-]*\d+\b"
            + @"|^\W*(?:v|version\s*)\d+(?:\.\d+)*\b"
            + @"|\b(?:v|version\s*)\d+(?:\.\d+)*\W*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RevisionNumber();
}