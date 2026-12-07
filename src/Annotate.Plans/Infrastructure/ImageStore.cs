using Annotate.Markdown;
using Annotate.Plans.Application;
using Annotate.Plans.Domain;

using Microsoft.EntityFrameworkCore;

namespace Annotate.Plans.Infrastructure;

internal sealed class ImageStore(IDbContextFactory<PlansDbContext> contexts, PlansSettings settings) : IImages, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    private string DirectoryPath =>
        Path.Combine(
            string.IsNullOrWhiteSpace(settings.ImageDirectory)
                ? throw new InvalidOperationException("Annotate image directory was not set.")
                : settings.ImageDirectory,
            "images");

    public void Dispose() => _gate.Dispose();

    public async Task<ImageOutcome> AddAsync(AddImage request, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await AddCoreAsync(request, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ImageFile?> ReadAsync(string imageId, int version, CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(imageId, "D", out Guid parsed) || version < 1)
        {
            return null;
        }

        await using PlansDbContext db = await contexts.CreateDbContextAsync(cancellationToken);
        await PlansDatabase.EnsureMigratedAsync(db, cancellationToken);
        ImageVersion? row = await db.ImageVersions.SingleOrDefaultAsync(
            item => item.ImageId == parsed.ToString("D") && item.Number == version,
            cancellationToken);
        if (row is null)
        {
            return null;
        }

        string path = Path.Combine(DirectoryPath, row.ContentHash);
        if (!File.Exists(path))
        {
            return null;
        }

        return new ImageFile(await File.ReadAllBytesAsync(path, cancellationToken), row.MediaType);
    }

    public async Task<IReadOnlyDictionary<string, ImageFile>> ReferencedAsync(
        string markdown,
        CancellationToken cancellationToken)
    {
        Dictionary<string, ImageFile> files = new(StringComparer.Ordinal);
        if (PlanMarkdown.Parse(markdown) is not ParseOutcome.Ok ok)
        {
            return files;
        }

        foreach (string destination in ImageReference.Destinations(ok.Document))
        {
            if (!ImageReference.TryPin(destination, out string imageId, out int version))
            {
                continue;
            }

            ImageFile? file = await ReadAsync(imageId, version, cancellationToken);
            if (file is not null)
            {
                files[destination] = file;
            }
        }

        return files;
    }

    public async Task SweepAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!Directory.Exists(DirectoryPath))
            {
                return;
            }

            await using PlansDbContext db = await contexts.CreateDbContextAsync(cancellationToken);
            await PlansDatabase.EnsureMigratedAsync(db, cancellationToken);
            List<string> hashes = await db.ImageVersions
                .Select(version => version.ContentHash)
                .ToListAsync(cancellationToken);
            HashSet<string> live = new(hashes, StringComparer.Ordinal);
            foreach (string path in Directory.EnumerateFiles(DirectoryPath))
            {
                if (!live.Contains(Path.GetFileName(path)))
                {
                    File.Delete(path);
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    internal static async Task<string?> RejectAsync(
        PlansDbContext db,
        string? planId,
        string? documentId,
        PlanDocument document,
        CancellationToken cancellationToken)
    {
        foreach (string destination in ImageReference.Destinations(document))
        {
            if (!ImageReference.IsStored(destination))
            {
                continue;
            }

            if (!ImageReference.TryPin(destination, out string imageId, out int version))
            {
                return "Image was not found.";
            }

            bool found = await (
                from row in db.ImageVersions
                join image in db.Images on row.ImageId equals image.Id
                where row.ImageId == imageId
                    && row.Number == version
                    && image.PlanId == planId
                    && image.DocumentId == documentId
                select row).AnyAsync(cancellationToken);
            if (!found)
            {
                return "Image was not found.";
            }
        }

        return null;
    }

    internal static async Task<List<string>> HashesForAsync(
        PlansDbContext db,
        IReadOnlyCollection<string> planIds,
        IReadOnlyCollection<string> documentIds,
        CancellationToken cancellationToken) =>
        await (
            from version in db.ImageVersions
            join image in db.Images on version.ImageId equals image.Id
            where (image.PlanId != null && planIds.Contains(image.PlanId))
                || (image.DocumentId != null && documentIds.Contains(image.DocumentId))
            select version.ContentHash).Distinct().ToListAsync(cancellationToken);

    internal static async Task RemoveAsync(
        PlansDbContext db,
        IReadOnlyCollection<string> planIds,
        IReadOnlyCollection<string> documentIds,
        CancellationToken cancellationToken)
    {
        List<StoredImage> images = await db.Images
            .Where(image =>
                (image.PlanId != null && planIds.Contains(image.PlanId))
                || (image.DocumentId != null && documentIds.Contains(image.DocumentId)))
            .ToListAsync(cancellationToken);
        db.Images.RemoveRange(images);
    }

    internal async Task ReleaseAsync(IReadOnlyCollection<string> hashes, CancellationToken cancellationToken)
    {
        if (hashes.Count == 0)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using PlansDbContext db = await contexts.CreateDbContextAsync(cancellationToken);
            await PlansDatabase.EnsureMigratedAsync(db, cancellationToken);
            List<string> stillUsed = await db.ImageVersions
                .Where(version => hashes.Contains(version.ContentHash))
                .Select(version => version.ContentHash)
                .ToListAsync(cancellationToken);
            HashSet<string> live = new(stillUsed, StringComparer.Ordinal);
            foreach (string hash in hashes)
            {
                if (live.Contains(hash))
                {
                    continue;
                }

                string path = Path.Combine(DirectoryPath, hash);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<ImageOutcome> AddCoreAsync(AddImage request, CancellationToken cancellationToken)
    {
        DecodeOutcome decoded = ImageContent.Decode(request.ContentBase64, request.MediaType);
        if (decoded is DecodeOutcome.Bad bad)
        {
            return new ImageOutcome.Refused(bad.Error);
        }

        DecodeOutcome.Ok image = (DecodeOutcome.Ok)decoded;

        string? planId = Blank(request.PlanId);
        string? documentId = Blank(request.DocumentId);
        if ((planId is null) == (documentId is null))
        {
            return new ImageOutcome.Refused("Image needs a plan or a document.");
        }

        string? imageId = Blank(request.ImageId);
        if (request.NewVersion && imageId is null)
        {
            return new ImageOutcome.Refused("A new version needs an image id.");
        }

        if (imageId is not null)
        {
            if (!Guid.TryParseExact(imageId, "D", out Guid parsed))
            {
                return new ImageOutcome.Refused("Image was not found.");
            }

            imageId = parsed.ToString("D");
        }

        await using PlansDbContext db = await contexts.CreateDbContextAsync(cancellationToken);
        await PlansDatabase.EnsureMigratedAsync(db, cancellationToken);
        ImageOutcome? closed = planId is not null
            ? await ClosedPlanAsync(db, planId, cancellationToken)
            : await ClosedDocumentAsync(db, documentId!, cancellationToken);
        if (closed is not null)
        {
            return closed;
        }

        List<OwnedVersion> owned = await OwnedAsync(db, planId, documentId, cancellationToken);
        OwnedVersion? same = owned.FirstOrDefault(version => version.Hash == image.Hash);
        if (same is not null)
        {
            return Stored(same.ImageId, same.Number, created: false);
        }

        if (imageId is null)
        {
            return await InsertAsync(db, planId, documentId, image, number: 1, imageId: NewId(), createdImage: true, cancellationToken);
        }

        if (owned.All(version => version.ImageId != imageId))
        {
            return new ImageOutcome.Refused("Image was not found.");
        }

        if (!request.NewVersion)
        {
            return new ImageOutcome.Refused("Say newVersion to append different bytes.");
        }

        int next = owned.Where(version => version.ImageId == imageId).Max(version => version.Number) + 1;
        return await InsertAsync(db, planId, documentId, image, next, imageId, createdImage: false, cancellationToken);
    }

    private async Task<ImageOutcome> InsertAsync(
        PlansDbContext db,
        string? planId,
        string? documentId,
        DecodeOutcome.Ok decoded,
        int number,
        string imageId,
        bool createdImage,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (createdImage)
        {
            db.Images.Add(new StoredImage(imageId, planId, documentId, now));
        }

        db.ImageVersions.Add(new ImageVersion(imageId, number, decoded.Hash, decoded.MediaType, decoded.Bytes.Length, now));
        await WriteAsync(decoded.Hash, decoded.Bytes, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Stored(imageId, number, created: true);
    }

    private static ImageOutcome.Stored Stored(string imageId, int version, bool created) =>
        new ImageOutcome.Stored(imageId, version, ImageReference.Reference(imageId, version), created);

    private static async Task<List<OwnedVersion>> OwnedAsync(
        PlansDbContext db,
        string? planId,
        string? documentId,
        CancellationToken cancellationToken) =>
        await (
            from version in db.ImageVersions
            join image in db.Images on version.ImageId equals image.Id
            where image.PlanId == planId && image.DocumentId == documentId
            select new OwnedVersion(image.Id, version.Number, version.ContentHash)).ToListAsync(cancellationToken);

    private static async Task<ImageOutcome?> ClosedPlanAsync(
        PlansDbContext db,
        string planId,
        CancellationToken cancellationToken)
    {
        Plan? plan = await db.Plans.SingleOrDefaultAsync(item => item.Id == planId, cancellationToken);
        if (plan is null)
        {
            return new ImageOutcome.Refused("Plan was not found.");
        }

        Project project = await db.Projects.SingleAsync(item => item.Id == plan.ProjectId, cancellationToken);
        if (project.ArchivedAt is not null)
        {
            return new ImageOutcome.ProjectArchived(project.DisplayName);
        }

        return plan.ArchivedAt is not null ? new ImageOutcome.PlanArchived(plan.Title) : null;
    }

    private static async Task<ImageOutcome?> ClosedDocumentAsync(
        PlansDbContext db,
        string documentId,
        CancellationToken cancellationToken)
    {
        Document? document = await db.Documents.SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);
        if (document is null)
        {
            return new ImageOutcome.Refused("Document was not found.");
        }

        Project project = await db.Projects.SingleAsync(item => item.Id == document.ProjectId, cancellationToken);
        if (project.ArchivedAt is not null)
        {
            return new ImageOutcome.ProjectArchived(project.DisplayName);
        }

        if (document.ArchivedAt is not null)
        {
            return new ImageOutcome.DocumentArchived(document.Title);
        }

        return document.ReadOnlyAt is not null ? new ImageOutcome.ReadOnlyDocument(document.Title) : null;
    }

    private async Task WriteAsync(string hash, byte[] bytes, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(DirectoryPath);
        string path = Path.Combine(DirectoryPath, hash);
        if (File.Exists(path))
        {
            return;
        }

        string temporary = path + ".tmp";
        await File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
        try
        {
            File.Move(temporary, path, overwrite: false);
        }
        catch (IOException)
        {
            File.Delete(temporary);
        }
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NewId() => Guid.NewGuid().ToString();

    private sealed record OwnedVersion(string ImageId, int Number, string Hash);
}