using System.Globalization;

using Annotate.Plans.Application;
using Annotate.Web.Components.Browse;

namespace Annotate.Web;

/// <summary>
/// Resolves the From and To revisions of a changes page and compares them.
/// To defaults to the newest revision, From to To's parent, or to To itself when it has none.
/// </summary>
internal static class RevisionChanges
{
    public delegate Task<(ComparedRevision Revision, string? ParentId)?> Read(RevisionId id);

    /// <summary>Null when from or to names no revision of the plan or document.</summary>
    public static async Task<ChangesViewModel?> LoadAsync(
        ChangesSubject subject,
        string? from,
        string? to,
        string? section,
        Read read)
    {
        IReadOnlyList<PlanRevision> revisions = subject.Revisions;
        PlanRevision? newer = string.IsNullOrEmpty(to) ? (revisions.Count == 0 ? null : revisions[^1]) : Find(revisions, to);
        if (newer is null || await read(newer.RevisionId) is not { } right)
        {
            return null;
        }

        PlanRevision? older = string.IsNullOrEmpty(from)
            ? revisions.FirstOrDefault(revision => revision.RevisionId.Value == right.ParentId) ?? newer
            : Find(revisions, from);
        if (older is null)
        {
            return null;
        }

        (ComparedRevision Revision, string? ParentId)? left = older == newer ? right : await read(older.RevisionId);
        if (left is null)
        {
            return null;
        }

        IReadOnlyList<ComparedSection> sections = RevisionComparison.Compare(left.Value.Revision, right.Revision);
        return new ChangesViewModel(subject, older.Number, newer.Number, sections, Selected(sections, section));
    }

    public static string Href(string basePath, int from, int to, int? section = null) =>
        $"{basePath}/changes?from={from}&to={to}" + (section is null ? "" : $"&section={section}");

    private static PlanRevision? Find(IReadOnlyList<PlanRevision> revisions, string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? revisions.FirstOrDefault(revision => revision.Number == number)
            : null;

    private static int Selected(IReadOnlyList<ComparedSection> sections, string? section)
    {
        if (int.TryParse(section, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            && number >= 1
            && number <= sections.Count)
        {
            return number;
        }

        for (int index = 0; index < sections.Count; index++)
        {
            if (sections[index].Change != SectionChange.Unchanged)
            {
                return index + 1;
            }
        }

        return sections.Count == 0 ? 0 : 1;
    }
}