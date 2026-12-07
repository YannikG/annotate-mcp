using System.Text;

namespace Annotate.Markdown;

public enum CaptionKind
{
    Figure,
    Table,
}

/// <summary>
/// A <c>Figure:</c> paragraph right after an image paragraph or a mermaid fence, or a <c>Table:</c> paragraph
/// right before a table. It is still a paragraph block with the same span; this record only reads it as a caption.
/// </summary>
public sealed record Caption(
    CaptionKind Kind,
    int Number,
    string? Key,
    int Start,
    int TitleStart,
    int TitleEnd,
    int End,
    int TargetStart,
    IReadOnlyList<Inline> Title);

/// <summary>
/// One <c>[^key]: entry</c> of a definitions paragraph. <see cref="Number"/> is null when nothing cites it.
/// The marker runs from <see cref="Start"/> to <see cref="TextStart"/>; the entry text from there to <see cref="End"/>.
/// </summary>
public sealed record ReferenceEntry(
    string Key,
    int? Number,
    int Start,
    int TextStart,
    int End,
    IReadOnlyList<Inline> Inlines);

/// <summary>
/// The numbers a revision gives its references, figures, and tables. Citations number references by first
/// citation; captions number figures and tables in source order. The page, the report, and the export read
/// the same numbers from here.
/// </summary>
public sealed class Numbering
{
    public static Numbering Empty { get; } = new([], [], new HashSet<int>(), [], []);

    private readonly Dictionary<string, int> _citations = new(StringComparer.Ordinal);

    private readonly Dictionary<string, int> _figures = new(StringComparer.Ordinal);

    private readonly Dictionary<string, int> _tables = new(StringComparer.Ordinal);

    private readonly HashSet<int> _definitions;

    internal Numbering(
        IReadOnlyList<ReferenceEntry> references,
        IReadOnlyList<Caption> captions,
        HashSet<int> definitions,
        IReadOnlyList<string> problems,
        IReadOnlyList<string> unused)
    {
        References = references;
        Captions = captions;
        _definitions = definitions;
        Unused = unused;
        Error = problems.Count == 0 ? null : string.Join(" ", problems);
        foreach (ReferenceEntry entry in references)
        {
            if (entry.Number is int number)
            {
                _citations.TryAdd(entry.Key, number);
            }
        }

        foreach (Caption caption in captions)
        {
            if (caption.Key is not null)
            {
                (caption.Kind == CaptionKind.Figure ? _figures : _tables).TryAdd(caption.Key, caption.Number);
            }
        }
    }

    /// <summary>Cited entries by number, then the entries nothing cites, in source order.</summary>
    public IReadOnlyList<ReferenceEntry> References { get; }

    public IReadOnlyList<Caption> Captions { get; }

    /// <summary>Definition keys that nothing cites.</summary>
    public IReadOnlyList<string> Unused { get; }

    /// <summary>Why a submit is refused: a citation or cross-reference without a target, or a key used twice.</summary>
    public string? Error { get; }

    public bool IsEmpty => References.Count == 0 && Captions.Count == 0;

    public int? Citation(string key) => _citations.TryGetValue(key, out int number) ? number : null;

    /// <summary>Whether the paragraph starting here holds reference definitions, which render in the References list.</summary>
    public bool Defines(int paragraphStart) => _definitions.Contains(paragraphStart);

    public Caption? CaptionAt(int paragraphStart) =>
        Captions.FirstOrDefault(caption => caption.Start == paragraphStart);

    /// <summary>The caption of the figure whose image paragraph or mermaid fence starts here.</summary>
    public Caption? FigureAt(int blockStart) =>
        Captions.FirstOrDefault(caption => caption.Kind == CaptionKind.Figure && caption.TargetStart == blockStart);

    public int? Target(CrossReferenceInline cross) =>
        (cross.Kind == CaptionKind.Figure ? _figures : _tables).TryGetValue(cross.Key, out int number) ? number : null;

    /// <summary><c>Fig. 1</c> or <c>Table II</c>, or null when the key names no caption.</summary>
    public string? Label(CrossReferenceInline cross) =>
        Target(cross) is int number
            ? cross.Kind == CaptionKind.Figure ? $"Fig. {number}" : $"Table {Roman(number)}"
            : null;

    /// <summary><c>Fig. 1.</c> before a figure caption, <c>TABLE I</c> above a table title.</summary>
    public static string Label(Caption caption) =>
        caption.Kind == CaptionKind.Figure ? $"Fig. {caption.Number}." : $"TABLE {Roman(caption.Number)}";

    public static string Roman(int number)
    {
        (int Value, string Digits)[] steps =
        [
            (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
            (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
        ];
        StringBuilder roman = new();
        foreach ((int value, string digits) in steps)
        {
            while (number >= value)
            {
                roman.Append(digits);
                number -= value;
            }
        }

        return roman.ToString();
    }
}