using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class RevisionEditTests
{
    private const string Parent = "# Storage\n\nKeep SQLite.\n\n| Store | Use |\n| --- | --- |\n| SQLite | plans |\n| Files | images |\n";

    [Fact]
    public async Task EditsBuildTheNextRevisionFromItsParent()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent, folder, null), CancellationToken.None));

        SubmitOutcome.Created second = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(
                Plan("", folder, first.Revision.Value, [new("| Files | images |", "| Disk | images |"), new("Disk", "Blob store")]),
                CancellationToken.None));

        string expected = Parent.Replace("| Files | images |", "| Blob store | images |", StringComparison.Ordinal);
        Assert.Equal(2, second.Number);
        Assert.Equal(first.Plan, second.Plan);
        Assert.Equal(expected, second.Markdown);
        RevisionDetail parent = Assert.IsType<RevisionDetail>(await plans.RevisionAsync(first.Revision, CancellationToken.None));
        RevisionDetail child = Assert.IsType<RevisionDetail>(await plans.RevisionAsync(second.Revision, CancellationToken.None));
        Assert.Equal(expected, child.Markdown);
        Assert.Equal(first.Revision.Value, child.ParentRevisionId);
        Assert.Equal(parent.Blocks[0].Key, child.Blocks[0].Key);
        Assert.Equal(parent.Blocks[1].Key, child.Blocks[1].Key);
    }

    [Fact]
    public async Task EmptyNewTextDeletes()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent, folder, null), CancellationToken.None));

        SubmitOutcome.Created second = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan("", folder, first.Revision.Value, [new("| Files | images |\n", "")]), CancellationToken.None));

        Assert.Equal(Parent.Replace("| Files | images |\n", "", StringComparison.Ordinal), second.Markdown);
    }

    [Theory]
    [InlineData("Postgres", "Keep Postgres.", "Edit 1: oldText was not found. Copy it exactly from the previous revision, after the edits before it, or send the full text.")]
    [InlineData("SQLite", "Postgres", "Edit 1: oldText occurs 2 times. Add surrounding text until it occurs once.")]
    [InlineData("", "Postgres", "Edit 1: oldText is empty. Copy the text to replace from the previous revision.")]
    [InlineData("Keep SQLite.", "Keep SQLite.", "The edits change nothing. Send at least one edit that changes the text.")]
    [InlineData("Keep SQLite.", "```\nKeep SQLite.", "The edits leave a code fence without its closing line. Keep or add the closing fence.")]
    public async Task ARefusedEditStoresNothing(string oldText, string newText, string error)
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent, folder, null), CancellationToken.None));

        SubmitOutcome outcome = await plans.SubmitAsync(
            Plan("", folder, first.Revision.Value, [new(oldText, newText)]),
            CancellationToken.None);

        Assert.Equal(error, Assert.IsType<SubmitOutcome.Refused>(outcome).Error);
        Assert.Single((await plans.PlanAsync(first.Plan, CancellationToken.None))!.Revisions);
    }

    [Fact]
    public async Task EditsNeedTheNewestRevisionAPreviousReviewAndNoFullText()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent, folder, null), CancellationToken.None));
        SubmitOutcome.Created second = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent + "\nMore.\n", folder, first.Revision.Value), CancellationToken.None));
        TextEdit[] edit = [new("Keep SQLite.", "Keep Postgres.")];

        Assert.Equal(
            "Revision 1 is not the newest revision; revision 2 is. Send the edits with the review id of the newest revision, or send the full text.",
            Refused(await plans.SubmitAsync(Plan("", folder, first.Revision.Value, edit), CancellationToken.None)));
        Assert.Equal(
            "Edits need previousReviewId. Send the full text for a first revision.",
            Refused(await plans.SubmitAsync(Plan("", folder, null, edit), CancellationToken.None)));
        Assert.Equal(
            "Send either the full text or edits, not both.",
            Refused(await plans.SubmitAsync(Plan(Parent, folder, first.Revision.Value, edit), CancellationToken.None)));
        Assert.Equal(
            "The edits change nothing. Send at least one edit that changes the text.",
            Refused(await plans.SubmitAsync(Plan("", folder, second.Revision.Value, []), CancellationToken.None)));
        Assert.Equal(2, (await plans.PlanAsync(first.Plan, CancellationToken.None))!.Revisions.Count);
    }

    [Fact]
    public async Task FullTextMayStillNameAnOlderParent()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Folder();
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent, folder, null), CancellationToken.None));
        Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent + "\nMore.\n", folder, first.Revision.Value), CancellationToken.None));

        SubmitOutcome.Created third = Assert.IsType<SubmitOutcome.Created>(
            await plans.SubmitAsync(Plan(Parent + "\nOther.\n", folder, first.Revision.Value), CancellationToken.None));

        Assert.Equal(3, third.Number);
    }

    [Fact]
    public async Task DocumentEditsKeepLockedSectionsAndRefuseChangingThem()
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IDocuments documents = host.GetRequiredService<IDocuments>();
        string folder = Folder();
        DocumentSubmitOutcome.Created created = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(Document("# Audit\n\nScope stays.\n\n# Next\n\nOpen point.\n", folder, null), CancellationToken.None));
        DocumentRevisionDetail first = Assert.IsType<DocumentRevisionDetail>(
            await documents.RevisionAsync(created.Revision, CancellationToken.None));
        Assert.IsType<DocumentChange.Done>(
            await documents.SetBlockLockAsync(created.Document, first.Blocks[0].Key, true, CancellationToken.None));

        DocumentSubmitOutcome changedLock = await documents.SubmitAsync(
            Document("", folder, created.Revision.Value, [new("Scope stays.", "Scope moved.")]),
            CancellationToken.None);
        Assert.Equal("A locked block was changed.", Assert.IsType<DocumentSubmitOutcome.Refused>(changedLock).Error);

        DocumentSubmitOutcome.Created second = Assert.IsType<DocumentSubmitOutcome.Created>(
            await documents.SubmitAsync(
                Document("", folder, created.Revision.Value, [new("Open point.", "Closed point.")]),
                CancellationToken.None));
        Assert.Equal(2, second.Number);
        Assert.Equal("# Audit\n\nScope stays.\n\n# Next\n\nClosed point.\n", second.Markdown);
        Assert.Equal(2, (await documents.DocumentAsync(created.Document, CancellationToken.None))!.Revisions.Count);
    }

    private static string Folder() => Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));

    private static string Refused(SubmitOutcome outcome) => Assert.IsType<SubmitOutcome.Refused>(outcome).Error;

    private static SubmitRevision Plan(string markdown, string folder, string? parent, IReadOnlyList<TextEdit>? edits = null) =>
        new(markdown, null, folder, null, parent, null, null, "Cursor", "claude-opus-4", Edits: edits);

    private static SubmitDocument Document(string markdown, string folder, string? parent, IReadOnlyList<TextEdit>? edits = null) =>
        new(markdown, null, folder, null, parent, "Cursor", "claude-opus-4", Edits: edits);
}