using Annotate.Plans.Application;
using Annotate.Reviews.Application;

namespace Annotate.Web.Components.Browse;

internal static class RevisionBody
{
    public static RevisionViewModel From(
        RevisionDetail revision,
        IReadOnlyList<Annotation>? annotations = null,
        bool approved = false,
        string? reviewId = null) =>
        new(
            revision.Number,
            revision.Blocks.Select(block => block.Key).ToArray(),
            revision.Markdown, annotations, revision.Summary, revision.StoryUrl, revision.AcceptanceCriteria,
            approved, revision.Attribution, revision.PlanId.Value, reviewId);

    public static RevisionViewModel FromDocument(
        DocumentRevisionDetail revision,
        IReadOnlyList<Annotation>? annotations = null,
        string? reviewId = null) =>
        new(
            revision.Number,
            revision.Blocks.Select(block => block.Key).ToArray(),
            revision.Markdown,
            annotations,
            revision.Summary,
            null,
            null,
            false,
            revision.Attribution,
            null,
            reviewId);
}