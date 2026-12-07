using Annotate.Plans.Domain;

using Microsoft.EntityFrameworkCore;

namespace Annotate.Plans.Infrastructure;

/// <summary>The one delete path for documents: revisions, blocks, locks, and images go with them.</summary>
internal static class DocumentRemoval
{
    internal sealed record Staged(IReadOnlyList<string> RevisionIds, IReadOnlyList<string> Hashes);

    /// <summary>
    /// Marks the documents and their images removed. It saves once on its own, so the caller wraps it and its own save
    /// in one transaction, commits, then passes <see cref="Staged.Hashes"/> to <see cref="ImageStore.ReleaseAsync"/> so
    /// files whose hash no longer has a version are deleted.
    /// </summary>
    public static async Task<Staged> StageAsync(
        PlansDbContext db,
        IReadOnlyList<string> documentIds,
        CancellationToken cancellationToken)
    {
        string[] ids = documentIds.ToArray();
        if (ids.Length == 0)
        {
            return new Staged([], []);
        }

        List<Revision> revisions = await db.Revisions
            .Where(revision => revision.DocumentId != null && ids.Contains(revision.DocumentId))
            .OrderBy(revision => revision.Number)
            .ToListAsync(cancellationToken);
        foreach (Revision revision in revisions)
        {
            revision.DetachParent();
        }

        await db.SaveChangesAsync(cancellationToken);
        List<string> hashes = await ImageStore.HashesForAsync(db, [], ids, cancellationToken);
        await ImageStore.RemoveAsync(db, [], ids, cancellationToken);
        db.Documents.RemoveRange(await db.Documents
            .Where(document => ids.Contains(document.Id))
            .ToListAsync(cancellationToken));
        return new Staged(revisions.Select(revision => revision.Id).ToArray(), hashes);
    }
}