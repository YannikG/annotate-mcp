namespace Annotate.Plans.Application;

/// <summary>One revision as the comparison reads it: its Markdown and its stored blocks.</summary>
public sealed record ComparedRevision(string Markdown, IReadOnlyList<RevisionBlock> Blocks);

public enum SectionChange
{
    Unchanged,
    Modified,
    Added,
    Deleted,
}

public enum LineChange
{
    Unchanged,
    Removed,
    Added,
    Modified,

    /// <summary>The side has no line here because the other side added or removed one.</summary>
    Empty,
}

/// <summary>A run of a line's text. Changed marks the words that differ inside a modified line.</summary>
public sealed record LinePiece(string Text, bool Changed);

/// <summary>One side of a row. Number is the line in the whole revision, or null on an empty side.</summary>
public sealed record LineCell(int? Number, LineChange Change, IReadOnlyList<LinePiece> Pieces);

public sealed record SideBySideRow(LineCell Old, LineCell New);

/// <summary>
/// A level-1 section of the newer revision, or of the older one when it was deleted.
/// Added and Removed count changed lines; a modified line counts once on each side.
/// </summary>
public sealed record ComparedSection(
    string Title,
    SectionChange Change,
    int Added,
    int Removed,
    IReadOnlyList<SideBySideRow> Rows);