using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

public sealed class RevisionComparisonTests
{
    [Fact]
    public async Task SectionsStartAtLevelOneHeadingsAfterAPreamble()
    {
        const string Markdown =
            "Intro line.\n\n# Alpha\n\nalpha\n\n## Inside\n\n```\n# not a heading\n```\n\nBeta\n===\n\nbeta\n";

        IReadOnlyList<ComparedSection> sections = await Compare(Markdown, Markdown);

        Assert.Equal(["Preamble", "Alpha", "Beta"], sections.Select(section => section.Title).ToArray());
        Assert.All(sections, section => Assert.Equal(SectionChange.Unchanged, section.Change));
        Assert.All(sections, section => Assert.Equal((0, 0), (section.Added, section.Removed)));
        Assert.Equal(["Intro line."], Texts(sections[0], row => row.Old));
        Assert.Equal(
            ["# Alpha", "", "alpha", "", "## Inside", "", "```", "# not a heading", "```"],
            Texts(sections[1], row => row.New));
    }

    [Fact]
    public async Task ChangedSectionIsModifiedAndNewSectionIsAdded()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Alpha\n\nalpha one\n\n# Beta\n\nbeta\n",
            "# Alpha\n\nalpha two\n\n# Beta\n\nbeta\n\n# Gamma\n\ngamma\n");

        Assert.Equal(
            [("Alpha", SectionChange.Modified, 1, 1), ("Beta", SectionChange.Unchanged, 0, 0), ("Gamma", SectionChange.Added, 3, 0)],
            sections.Select(section => (section.Title, section.Change, section.Added, section.Removed)).ToArray());
        Assert.All(sections[2].Rows, row => Assert.Equal(LineChange.Empty, row.Old.Change));
        Assert.All(sections[2].Rows, row => Assert.Equal(LineChange.Added, row.New.Change));
    }

    [Fact]
    public async Task DeletedSectionKeepsItsPlace()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Alpha\n\na\n\n# Beta\n\nb\n\n# Gamma\n\nc\n",
            "# Alpha\n\na\n\n# Gamma\n\nc\n");

        Assert.Equal(
            [("Alpha", SectionChange.Unchanged), ("Beta", SectionChange.Deleted), ("Gamma", SectionChange.Unchanged)],
            sections.Select(section => (section.Title, section.Change)).ToArray());
        Assert.Equal((0, 3), (sections[1].Added, sections[1].Removed));
        Assert.Equal([5, 6, 7], sections[1].Rows.Select(row => row.Old.Number ?? 0).ToArray());
        Assert.All(sections[1].Rows, row => Assert.Null(row.New.Number));
    }

    [Fact]
    public async Task ReorderedSectionsMatchByHeadingAndFollowTheNewOrder()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Alpha\n\na\n\n# Beta\n\nb\n",
            "# Beta\n\nb\n\n# Alpha\n\na\n");

        Assert.Equal(
            [("Beta", SectionChange.Unchanged), ("Alpha", SectionChange.Unchanged)],
            sections.Select(section => (section.Title, section.Change)).ToArray());
    }

    [Fact]
    public async Task RenamedHeadingMatchesByItsBlocks()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Old name\n\nKeep this paragraph.\n\nAnd this one.\n\n# Other\n\nother\n",
            "# New name\n\nKeep this paragraph.\n\nAnd this one.\n\n# Other\n\nother\n");

        Assert.Equal(
            [("New name", SectionChange.Modified, 1, 1), ("Other", SectionChange.Unchanged, 0, 0)],
            sections.Select(section => (section.Title, section.Change, section.Added, section.Removed)).ToArray());
        SideBySideRow heading = sections[0].Rows[0];
        Assert.Equal(LineChange.Modified, heading.Old.Change);
        Assert.Equal(["Old"], Changed(heading.Old));
        Assert.Equal(["New"], Changed(heading.New));
    }

    [Fact]
    public async Task RepeatedHeadingsPairInOrder()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Notes\n\na\n\n# Notes\n\nb\n",
            "# Notes\n\na\n\n# Notes\n\nB\n");

        Assert.Equal(
            [SectionChange.Unchanged, SectionChange.Modified],
            sections.Select(section => section.Change).ToArray());
    }

    [Fact]
    public async Task RowsCarryRevisionLineNumbersAndChangedWords()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Alpha\n\nalpha\n\n# Beta\n\nThe quick fox\n",
            "# Alpha\n\nalpha\n\n# Beta\n\nThe slow fox\n\nnew line\n");

        ComparedSection beta = sections[1];
        Assert.Equal(SectionChange.Modified, beta.Change);
        Assert.Equal((3, 1), (beta.Added, beta.Removed));
        Assert.Equal(
            [(5, 5, LineChange.Unchanged), (6, 6, LineChange.Unchanged), (7, 7, LineChange.Modified), (null, 8, LineChange.Empty), (null, 9, LineChange.Empty)],
            beta.Rows.Select(row => (row.Old.Number, row.New.Number, row.Old.Change)).ToArray());
        Assert.Equal(
            [LineChange.Unchanged, LineChange.Unchanged, LineChange.Modified, LineChange.Added, LineChange.Added],
            beta.Rows.Select(row => row.New.Change).ToArray());
        SideBySideRow changed = beta.Rows[2];
        Assert.Equal("The quick fox", string.Concat(changed.Old.Pieces.Select(piece => piece.Text)));
        Assert.Equal("The slow fox", string.Concat(changed.New.Pieces.Select(piece => piece.Text)));
        Assert.Equal(["quick"], Changed(changed.Old));
        Assert.Equal(["slow"], Changed(changed.New));
        Assert.Empty(beta.Rows[3].Old.Pieces);
        Assert.Equal([new LinePiece("new line", false)], beta.Rows[4].New.Pieces);
    }

    [Fact]
    public async Task WhitespaceChangesCount()
    {
        ComparedSection section = Assert.Single(await Compare("# Alpha\n\nword two\n", "# Alpha\n\nword  two\n"));

        Assert.Equal((SectionChange.Modified, 1, 1), (section.Change, section.Added, section.Removed));
        Assert.Equal(LineChange.Modified, section.Rows[2].New.Change);
    }

    [Fact]
    public async Task LineEndingsAloneLeaveASectionUnchanged()
    {
        ComparedSection section = Assert.Single(await Compare("# Alpha\r\n\r\nalpha\r\n", "# Alpha\n\nalpha\n"));

        Assert.Equal((SectionChange.Unchanged, 0, 0), (section.Change, section.Added, section.Removed));
    }

    [Fact]
    public async Task ATrailingSectionFollowedByANewOneStaysUnchanged()
    {
        IReadOnlyList<ComparedSection> sections = await Compare(
            "# Alpha\n\nalpha",
            "# Alpha\n\nalpha\n\n# Beta\n\nbeta\n");

        Assert.Equal(
            [SectionChange.Unchanged, SectionChange.Added],
            sections.Select(section => section.Change).ToArray());
    }

    private static string[] Texts(ComparedSection section, Func<SideBySideRow, LineCell> side) =>
        section.Rows.Select(row => string.Concat(side(row).Pieces.Select(piece => piece.Text))).ToArray();

    private static string[] Changed(LineCell cell) =>
        cell.Pieces.Where(piece => piece.Changed).Select(piece => piece.Text.Trim()).Where(text => text.Length > 0).ToArray();

    private static async Task<IReadOnlyList<ComparedSection>> Compare(string older, string newer)
    {
        await using OpenPlans open = await OpenPlans.Open();
        await using ServiceProvider host = open.Plans();
        IPlans plans = host.GetRequiredService<IPlans>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created first = Assert.IsType<SubmitOutcome.Created>(await plans.SubmitAsync(
            new SubmitRevision(older, null, folder, null, null, null, null, "Cursor", "claude-opus-4"),
            CancellationToken.None));
        SubmitOutcome.Created second = Assert.IsType<SubmitOutcome.Created>(await plans.SubmitAsync(
            new SubmitRevision(newer, null, folder, null, first.Revision.Value, null, null, "Cursor", "claude-opus-4"),
            CancellationToken.None));
        RevisionDetail left = (await plans.RevisionAsync(first.Revision, CancellationToken.None))!;
        RevisionDetail right = (await plans.RevisionAsync(second.Revision, CancellationToken.None))!;
        return RevisionComparison.Compare(new(left.Markdown, left.Blocks), new(right.Markdown, right.Blocks));
    }
}