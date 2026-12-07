using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class ImageStoreTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];

    private static readonly byte[] OtherPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x02];

    [Fact]
    public async Task SameBytesReturnTheExistingImageAndWriteOneFile()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IImages images = host.GetRequiredService<IImages>();
        SubmitOutcome.Created created = await Submit(plans, "# Plan\n");

        ImageOutcome.Stored first = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, Png, created.Plan.Value, null));
        ImageOutcome.Stored second = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, Png, created.Plan.Value, null));

        Assert.True(first.Created);
        Assert.False(second.Created);
        Assert.Equal(first.ImageId, second.ImageId);
        Assert.Equal(1, second.Version);
        Assert.Equal(ImageReference.Reference(first.ImageId, 1), second.Reference);
        Assert.Equal(1, Files(open));
        Assert.Equal(Png, (await images.ReadAsync(first.ImageId, 1, CancellationToken.None))!.Bytes);
    }

    [Fact]
    public async Task DifferentBytesWithoutNewVersionWriteNothing()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IImages images = host.GetRequiredService<IImages>();
        SubmitOutcome.Created created = await Submit(host.GetRequiredService<IPlans>(), "# Plan\n");
        ImageOutcome.Stored first = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, Png, created.Plan.Value, null));

        ImageOutcome.Refused refused = Assert.IsType<ImageOutcome.Refused>(
            await Add(images, OtherPng, created.Plan.Value, null, first.ImageId));

        Assert.Equal("Say newVersion to append different bytes.", refused.Error);
        Assert.Equal(1, Files(open));
        Assert.Null(await images.ReadAsync(first.ImageId, 2, CancellationToken.None));
    }

    [Fact]
    public async Task NewVersionAppendsAndLeavesTheFirstReadable()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created created = await Submit(plans, "# Plan\n", folder: folder);
        ImageOutcome.Stored first = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, Png, created.Plan.Value, null));

        ImageOutcome.Stored again = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, Png, created.Plan.Value, null, first.ImageId, newVersion: true));
        ImageOutcome.Stored second = Assert.IsType<ImageOutcome.Stored>(
            await Add(images, OtherPng, created.Plan.Value, null, first.ImageId, newVersion: true));

        Assert.False(again.Created);
        Assert.Equal(1, again.Version);
        Assert.True(second.Created);
        Assert.Equal(first.ImageId, second.ImageId);
        Assert.Equal(2, second.Version);
        Assert.Equal(2, Files(open));
        Assert.Equal(Png, (await images.ReadAsync(first.ImageId, 1, CancellationToken.None))!.Bytes);
        Assert.Equal(OtherPng, (await images.ReadAsync(first.ImageId, 2, CancellationToken.None))!.Bytes);

        string markdown = $"# Plan\n\n![Floor]({second.Reference})\n";
        SubmitOutcome.Created revision = await Submit(plans, markdown, created.Revision.Value, folder);
        Assert.Equal(2, revision.Number);
        Assert.Contains(second.Reference, (await plans.RevisionAsync(revision.Revision, CancellationToken.None))!.Markdown, StringComparison.Ordinal);

        SubmitOutcome missing = await plans.SubmitAsync(
            Request($"# Plan\n\n![Floor]({ImageReference.Reference(first.ImageId, 9)})\n", created.Revision.Value, folder),
            CancellationToken.None);
        Assert.Equal("Image was not found.", Assert.IsType<SubmitOutcome.Refused>(missing).Error);
        Assert.Equal(2, (await plans.PlanAsync(created.Plan, CancellationToken.None))!.Revisions.Count);
    }

    [Fact]
    public async Task ArchivedPlanAndReadOnlyDocumentRefuse()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created plan = await Submit(plans, "# Plan\n", folder: folder);
        DocumentSubmitOutcome.Created document = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(new SubmitDocument("# Audit\n", null, folder, null, null, "Cursor", "claude-opus-4"), CancellationToken.None));
        Assert.IsType<PlanChange.Done>(await plans.ArchivePlanAsync(plan.Plan, CancellationToken.None));
        Assert.IsType<DocumentChange.Done>(await documents.SetReadOnlyAsync(document.Document, true, CancellationToken.None));

        Assert.IsType<ImageOutcome.PlanArchived>(await Add(images, Png, plan.Plan.Value, null));
        Assert.IsType<ImageOutcome.ReadOnlyDocument>(await Add(images, Png, null, document.Document.Value));
        Assert.Equal(0, Files(open));
        Assert.Equal(
            "Image needs a plan or a document.",
            Assert.IsType<ImageOutcome.Refused>(await Add(images, Png, plan.Plan.Value, document.Document.Value)).Error);
        Assert.Equal(
            "A new version needs an image id.",
            Assert.IsType<ImageOutcome.Refused>(await images.AddAsync(
                new AddImage(Convert.ToBase64String(Png), null, plan.Plan.Value, null, null, true),
                CancellationToken.None)).Error);
        Assert.Equal(
            "Image type was rejected.",
            Assert.IsType<ImageOutcome.Refused>(await images.AddAsync(
                new AddImage(Convert.ToBase64String(Png), "image/jpeg", null, document.Document.Value, null, false),
                CancellationToken.None)).Error);
    }

    [Fact]
    public async Task DeleteRemovesAFileOnlyWhenNothingElseCitesTheHash()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created plan = await Submit(plans, "# Plan\n", folder: folder);
        DocumentSubmitOutcome.Created document = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(new SubmitDocument("# Audit\n", null, folder, null, null, "Cursor", "claude-opus-4"), CancellationToken.None));
        await Add(images, Png, plan.Plan.Value, null);
        ImageOutcome.Stored copy = Assert.IsType<ImageOutcome.Stored>(await Add(images, Png, null, document.Document.Value));
        Assert.True(copy.Created);
        Assert.Equal(1, Files(open));

        await plans.ArchivePlanAsync(plan.Plan, CancellationToken.None);
        await plans.RestorePlanAsync(plan.Plan, CancellationToken.None);
        Assert.Equal(1, Files(open));

        Assert.IsType<PlanChange.Done>(await plans.DeletePlanAsync(plan.Plan, CancellationToken.None));
        Assert.Equal(1, Files(open));
        Assert.NotNull(await images.ReadAsync(copy.ImageId, 1, CancellationToken.None));

        string orphan = Path.Combine(open.ImageDirectory, "images", "orphan");
        await File.WriteAllBytesAsync(orphan, [1, 2, 3]);
        await images.SweepAsync(CancellationToken.None);
        Assert.False(File.Exists(orphan));
        Assert.Equal(1, Files(open));

        Assert.IsType<DocumentChange.Done>(await documents.DeleteAsync(document.Document, CancellationToken.None));
        Assert.Equal(0, Files(open));
    }

    [Fact]
    public async Task DocumentSubmitNamingAMissingVersionInsertsNothing()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        DocumentSubmitOutcome.Created document = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(new SubmitDocument("# Audit\n", null, folder, null, null, "Cursor", "claude-opus-4"), CancellationToken.None));
        ImageOutcome.Stored stored = Assert.IsType<ImageOutcome.Stored>(await Add(images, Png, null, document.Document.Value));

        DocumentSubmitOutcome missing = await documents.SubmitAsync(
            new SubmitDocument($"# Audit\n\n![Floor]({ImageReference.Reference(stored.ImageId, 2)})\n", null, folder, null, document.Revision.Value, "Cursor", "claude-opus-4"),
            CancellationToken.None);

        Assert.Equal("Image was not found.", Assert.IsType<DocumentSubmitOutcome.Refused>(missing).Error);
        Assert.Single((await documents.DocumentAsync(document.Document, CancellationToken.None))!.Revisions);
    }

    [Fact]
    public async Task AMixedCaseReferenceToAnUnknownVersionIsRefused()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created created = await Submit(plans, "# Plan\n", folder: folder);
        ImageOutcome.Stored stored = Assert.IsType<ImageOutcome.Stored>(await Add(images, Png, created.Plan.Value, null));

        SubmitOutcome first = await plans.SubmitAsync(
            Request($"# Plan\n\n![Floor](Annotate-Image:{stored.ImageId}/1)\n", null, folder), CancellationToken.None);
        SubmitOutcome unknown = await plans.SubmitAsync(
            Request($"# Plan\n\n![Floor](ANNOTATE-IMAGE:{stored.ImageId}/99)\n", created.Revision.Value, folder),
            CancellationToken.None);

        Assert.Equal("Image was not found.", Assert.IsType<SubmitOutcome.Refused>(first).Error);
        Assert.Equal("Image was not found.", Assert.IsType<SubmitOutcome.Refused>(unknown).Error);
        Assert.Single((await plans.PlanAsync(created.Plan, CancellationToken.None))!.Revisions);
    }

    [Fact]
    public async Task SvgIsRefusedAndWritesNothing()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IImages images = host.GetRequiredService<IImages>();
        SubmitOutcome.Created created = await Submit(host.GetRequiredService<IPlans>(), "# Plan\n");
        byte[] svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"u8.ToArray();

        Assert.IsType<ImageOutcome.Refused>(await images.AddAsync(
            new AddImage(Convert.ToBase64String(svg), "image/svg+xml", created.Plan.Value, null, null, false),
            CancellationToken.None));
        Assert.IsType<ImageOutcome.Refused>(await images.AddAsync(
            new AddImage(Convert.ToBase64String(svg), null, created.Plan.Value, null, null, false),
            CancellationToken.None));
        Assert.Equal(0, Files(open));
    }

    [Fact]
    public async Task DeleteProjectRemovesItsFiles()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IImages images = host.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created plan = await Submit(plans, "# Plan\n", folder: folder);
        DocumentSubmitOutcome.Created document = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(new SubmitDocument("# Audit\n", null, folder, null, null, "Cursor", "claude-opus-4"), CancellationToken.None));
        await Add(images, Png, plan.Plan.Value, null);
        await Add(images, OtherPng, null, document.Document.Value);
        Assert.Equal(2, Files(open));

        Assert.IsType<ProjectChange.Done>(await plans.DeleteProjectAsync(plan.Project, CancellationToken.None));

        Assert.Equal(0, Files(open));
    }

    private static int Files(OpenPlans open)
    {
        string folder = Path.Combine(open.ImageDirectory, "images");
        return Directory.Exists(folder) ? Directory.GetFiles(folder).Length : 0;
    }

    private static Task<ImageOutcome> Add(IImages images, byte[] bytes, string? planId, string? documentId, string? imageId = null, bool newVersion = false) =>
        images.AddAsync(new AddImage(Convert.ToBase64String(bytes), "image/png", planId, documentId, imageId, newVersion), CancellationToken.None);

    private static async Task<SubmitOutcome.Created> Submit(IPlans plans, string markdown, string? parent = null, string? folder = null)
    {
        SubmitOutcome outcome = await plans.SubmitAsync(Request(markdown, parent, folder), CancellationToken.None);
        return Assert.IsType<SubmitOutcome.Created>(outcome);
    }

    private static SubmitRevision Request(string markdown, string? parent, string? folder = null) =>
        new(markdown, null, folder ?? Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N")), null, parent, null, null, "Cursor", "claude-opus-4");
}