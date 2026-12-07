using Annotate.Plans.Application;

namespace Annotate.Web;

/// <summary>The number of a revision's parent among its plan's or document's revisions.</summary>
internal static class ParentNumbers
{
    /// <summary>Null when the revision has no parent or the parent is not among the revisions.</summary>
    public static int? Of(IEnumerable<PlanRevision>? revisions, string? parentRevisionId) =>
        parentRevisionId is null
            ? null
            : revisions?.FirstOrDefault(revision => revision.RevisionId.Value == parentRevisionId)?.Number;
}