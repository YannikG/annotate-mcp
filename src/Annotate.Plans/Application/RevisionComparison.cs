using DiffPlex;
using DiffPlex.Chunkers;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace Annotate.Plans.Application;

/// <summary>
/// Compares two revisions section by section, where each level-1 heading starts a section.
/// Sections match by heading text, in order; then a renamed heading matches the unmatched section
/// that shares the most stored block keys, and then the most block content hashes.
/// The result follows the newer revision, with a deleted section where it stood in the older one.
/// </summary>
public static class RevisionComparison
{
    public static IReadOnlyList<ComparedSection> Compare(ComparedRevision older, ComparedRevision newer)
    {
        IReadOnlyList<MarkdownSection> left = MarkdownSections.Split(older);
        IReadOnlyList<MarkdownSection> right = MarkdownSections.Split(newer);
        int?[] partners = Match(left, right);
        List<(int? Old, int? New)> order = Order(left.Count, partners);
        return order
            .Select(pair => Section(pair.Old is { } o ? left[o] : null, pair.New is { } n ? right[n] : null))
            .ToArray();
    }

    private static int?[] Match(IReadOnlyList<MarkdownSection> left, IReadOnlyList<MarkdownSection> right)
    {
        int?[] partners = new int?[right.Count];
        bool[] used = new bool[left.Count];
        Pair(left, right, partners, used, (old, @new) =>
            old.Preamble == @new.Preamble && string.Equals(old.Title, @new.Title, StringComparison.Ordinal) ? 1 : 0);
        Pair(left, right, partners, used, (old, @new) =>
            old.Preamble || @new.Preamble ? 0 : old.Keys.Count(@new.Keys.Contains));
        Pair(left, right, partners, used, (old, @new) =>
            old.Preamble || @new.Preamble ? 0 : old.Hashes.Count(@new.Hashes.Contains));
        return partners;
    }

    private static void Pair(
        IReadOnlyList<MarkdownSection> left,
        IReadOnlyList<MarkdownSection> right,
        int?[] partners,
        bool[] used,
        Func<MarkdownSection, MarkdownSection, int> score)
    {
        for (int n = 0; n < right.Count; n++)
        {
            if (partners[n] is not null)
            {
                continue;
            }

            int best = -1;
            int bestScore = 0;
            for (int o = 0; o < left.Count; o++)
            {
                int value = used[o] ? 0 : score(left[o], right[n]);
                if (value > bestScore)
                {
                    best = o;
                    bestScore = value;
                }
            }

            if (best >= 0)
            {
                partners[n] = best;
                used[best] = true;
            }
        }
    }

    private static List<(int? Old, int? New)> Order(int oldCount, int?[] partners)
    {
        List<(int? Old, int? New)> order = partners.Select((old, n) => (old, (int?)n)).ToList();
        HashSet<int> matched = partners.OfType<int>().ToHashSet();
        for (int o = 0; o < oldCount; o++)
        {
            if (matched.Contains(o))
            {
                continue;
            }

            int after = order.FindLastIndex(pair => pair.Old < o);
            if (after < 0)
            {
                after = order.FindIndex(pair => pair.Old is not null) - 1;
                after = after < -1 ? -1 : after;
            }

            order.Insert(after + 1, (o, null));
        }

        return order;
    }

    private static ComparedSection Section(MarkdownSection? old, MarkdownSection? @new)
    {
        if (old is null)
        {
            SideBySideRow[] added = Whole(@new!, LineChange.Added).Select(cell => new SideBySideRow(Empty, cell)).ToArray();
            return new ComparedSection(@new!.Title, SectionChange.Added, added.Length, 0, added);
        }

        if (@new is null)
        {
            SideBySideRow[] removed = Whole(old, LineChange.Removed).Select(cell => new SideBySideRow(cell, Empty)).ToArray();
            return new ComparedSection(old.Title, SectionChange.Deleted, 0, removed.Length, removed);
        }

        SideBySideDiffModel model = SideBySideDiffBuilder.Diff(
            Differ.Instance,
            old.Text,
            @new.Text,
            ignoreWhiteSpace: false,
            ignoreCase: false,
            LineChunker.Instance,
            WordChunker.Instance);
        SideBySideRow[] rows = model.OldText.Lines
            .Zip(model.NewText.Lines, (left, right) => new SideBySideRow(Cell(left, old.FirstLine), Cell(right, @new.FirstLine)))
            .ToArray();
        SectionChange change = rows.All(row => row.Old.Change == LineChange.Unchanged && row.New.Change == LineChange.Unchanged)
            ? SectionChange.Unchanged
            : SectionChange.Modified;
        return new ComparedSection(
            @new.Title,
            change,
            rows.Count(row => row.New.Change is LineChange.Added or LineChange.Modified),
            rows.Count(row => row.Old.Change is LineChange.Removed or LineChange.Modified),
            rows);
    }

    private static LineCell Empty { get; } = new(null, LineChange.Empty, []);

    private static IEnumerable<LineCell> Whole(MarkdownSection section, LineChange change) =>
        MarkdownSections.Lines(section.Text)
            .Select((line, index) => new LineCell(section.FirstLine + index, change, [new LinePiece(line, false)]));

    private static LineCell Cell(DiffPiece line, int firstLine)
    {
        if (line.Type == ChangeType.Imaginary || line.Position is null)
        {
            return Empty;
        }

        int number = firstLine + line.Position.Value - 1;
        return line.Type switch
        {
            ChangeType.Modified => new LineCell(number, LineChange.Modified, Pieces(line.SubPieces)),
            ChangeType.Deleted => new LineCell(number, LineChange.Removed, [new LinePiece(line.Text ?? "", false)]),
            ChangeType.Inserted => new LineCell(number, LineChange.Added, [new LinePiece(line.Text ?? "", false)]),
            _ => new LineCell(number, LineChange.Unchanged, [new LinePiece(line.Text ?? "", false)]),
        };
    }

    private static LinePiece[] Pieces(IEnumerable<DiffPiece> words)
    {
        List<LinePiece> pieces = [];
        foreach (DiffPiece word in words)
        {
            if (word.Type == ChangeType.Imaginary || string.IsNullOrEmpty(word.Text))
            {
                continue;
            }

            bool changed = word.Type != ChangeType.Unchanged;
            if (pieces.Count > 0 && pieces[^1].Changed == changed)
            {
                pieces[^1] = pieces[^1] with { Text = pieces[^1].Text + word.Text };
                continue;
            }

            pieces.Add(new LinePiece(word.Text, changed));
        }

        return pieces.ToArray();
    }
}