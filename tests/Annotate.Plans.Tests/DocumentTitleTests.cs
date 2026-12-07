using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class DocumentTitleTests
{
    [Fact]
    public async Task TitleStaysUntilTheAgentNamesAnother()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        string folder = Folder();

        DocumentSubmitOutcome.Created first = Created(await documents.SubmitAsync(
            Request("# Audit\n\nFirst.\n", folder, null, summary: "Initial pass"), CancellationToken.None));
        Assert.Equal("Initial pass", await Title(documents, first.Document));

        DocumentSubmitOutcome.Created second = Created(await documents.SubmitAsync(
            Request("# Rev. 2: Audit\n\nSecond.\n", folder, first.Revision.Value, summary: "Second pass"), CancellationToken.None));
        Assert.Equal("Initial pass", await Title(documents, first.Document));

        DocumentSubmitOutcome.Created third = Created(await documents.SubmitAsync(
            Request("# Audit\n\nThird.\n", folder, second.Revision.Value, title: "  Storage audit  "), CancellationToken.None));
        Assert.Equal("Storage audit", await Title(documents, first.Document));

        Created(await documents.SubmitAsync(
            Request("# Audit\n\nFourth.\n", folder, third.Revision.Value, title: " "), CancellationToken.None));
        Assert.Equal("Storage audit", await Title(documents, first.Document));

        DocumentSubmitOutcome.Created named = Created(await documents.SubmitAsync(
            Request("# Heading\n\nBody.\n", folder, null, summary: "Summary", title: "Chosen"), CancellationToken.None));
        Assert.Equal("Chosen", await Title(documents, named.Document));
    }

    [Theory]
    [InlineData("Rev. 3: Storage audit")]
    [InlineData("Rev 3")]
    [InlineData("revision 2 of the audit")]
    [InlineData("v3")]
    [InlineData("V2 of the audit")]
    [InlineData("Storage audit, Version 2")]
    [InlineData("rev-3")]
    [InlineData("Revision #3")]
    [InlineData("Revision II")]
    [InlineData("Draft 2")]
    [InlineData("Storage audit draft-3")]
    [InlineData("v3: Storage audit")]
    [InlineData("Version 2 – Storage audit")]
    [InlineData("Storage audit v3")]
    [InlineData("Storage audit (v2)")]
    public async Task TitleThatNamesARevisionIsRefusedAndWritesNothing(string title)
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();

        DocumentSubmitOutcome refusedNew = await documents.SubmitAsync(
            Request("# Audit\n\nFirst.\n", folder, null, title: title), CancellationToken.None);
        Assert.Equal(TitleRefusal, Assert.IsType<DocumentSubmitOutcome.Refused>(refusedNew).Error);
        Assert.Empty(await plans.ProjectsAsync(CancellationToken.None));

        DocumentSubmitOutcome.Created first = Created(await documents.SubmitAsync(
            Request("# Audit\n\nFirst.\n", folder, null), CancellationToken.None));
        DocumentSubmitOutcome refusedNext = await documents.SubmitAsync(
            Request("# Audit\n\nSecond.\n", folder, first.Revision.Value, title: title), CancellationToken.None);
        Assert.Equal(TitleRefusal, Assert.IsType<DocumentSubmitOutcome.Refused>(refusedNext).Error);
        DocumentDetail detail = (await documents.DocumentAsync(first.Document, CancellationToken.None))!;
        Assert.Equal("Audit", detail.Title);
        Assert.Single(detail.Revisions);
    }

    [Theory]
    [InlineData("SVG export")]
    [InlineData("Level 3 cleanup")]
    [InlineData("IPv6 rollout")]
    [InlineData("Reverse proxy")]
    [InlineData("Conversion notes")]
    [InlineData("OAuth v2 migration")]
    [InlineData("Node v20 upgrade")]
    [InlineData("TLS version 1.3 rollout")]
    [InlineData("Revision mix of the storage audit")]
    [InlineData("Review notes")]
    [InlineData("Drafting guide")]
    public async Task TitleThatOnlyLooksLikeARevisionIsKept(string title)
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();

        DocumentSubmitOutcome.Created created = Created(await documents.SubmitAsync(
            Request("# Audit\n\nFirst.\n", Folder(), null, title: title), CancellationToken.None));

        Assert.Equal(title, await Title(documents, created.Document));
    }

    [Fact]
    public async Task TitleLongerThanAColumnIsRefused()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();

        DocumentSubmitOutcome outcome = await documents.SubmitAsync(
            Request("# Audit\n", Folder(), null, title: new string('T', 301)), CancellationToken.None);

        Assert.Equal("Title exceeds 300 characters.", Assert.IsType<DocumentSubmitOutcome.Refused>(outcome).Error);
    }

    private const string TitleRefusal = "Title names a revision. Name the topic and leave the revision number out.";

    private static DocumentSubmitOutcome.Created Created(DocumentSubmitOutcome outcome) =>
        Assert.IsType<DocumentSubmitOutcome.Created>(outcome);

    private static async Task<string> Title(IDocuments documents, DocumentId id) =>
        (await documents.DocumentAsync(id, CancellationToken.None))!.Title;

    private static string Folder() => Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

    private static SubmitDocument Request(
        string markdown, string folder, string? parent, string? summary = null, string? title = null) =>
        new(markdown, summary, folder, null, parent, "Cursor", "claude-opus-4", Title: title);
}