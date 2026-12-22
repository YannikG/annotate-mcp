using Annotate.Plans.Application;
using Annotate.Plans.Domain;

using Microsoft.EntityFrameworkCore;

namespace Annotate.Plans.Infrastructure;

internal static class EditedRevision
{
    /// <summary>The Markdown to store: the full text as sent, or the newest revision with the edits applied.</summary>
    public static async Task<(string Markdown, string? Error)> ResolveAsync(
        PlansDbContext db,
        string markdown,
        string? parentRevisionId,
        IReadOnlyList<TextEdit>? edits,
        bool document,
        CancellationToken cancellationToken)
    {
        if (edits is null)
        {
            return (markdown, null);
        }

        if (!string.IsNullOrEmpty(markdown))
        {
            return ("", "Send either the full text or edits, not both.");
        }

        if (string.IsNullOrWhiteSpace(parentRevisionId))
        {
            return ("", "Edits need previousReviewId. Send the full text for a first revision.");
        }

        Revision? parent = await db.Revisions.SingleOrDefaultAsync(item => item.Id == parentRevisionId, cancellationToken);
        string? owner = document ? parent?.DocumentId : parent?.PlanId;
        if (parent is null || owner is null)
        {
            return ("", "Previous revision was not found.");
        }

        int newest = await db.Revisions
            .Where(item => document ? item.DocumentId == owner : item.PlanId == owner)
            .MaxAsync(item => item.Number, cancellationToken);
        if (newest != parent.Number)
        {
            return ("", $"Revision {parent.Number} is not the newest revision; revision {newest} is. Send the edits with the review id of the newest revision, or send the full text.");
        }

        return RevisionEdits.Apply(parent.Markdown, edits);
    }
}