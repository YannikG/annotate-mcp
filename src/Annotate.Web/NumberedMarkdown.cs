using System.Text;

using Annotate.Markdown;

namespace Annotate.Web;

/// <summary>One replacement of a source span in an exported revision.</summary>
internal readonly record struct SourceEdit(int Start, int End, string Text);

/// <summary>
/// The Markdown export with the numbers the page shows: <c>[^key]</c> becomes <c>[n]</c>, <c>[@fig:key]</c>
/// becomes <c>Fig. n</c>, a caption starts with its label, and the definitions move to a References list at the end.
/// A marker that names nothing stays as written.
/// </summary>
internal static class NumberedMarkdown
{
    public static List<SourceEdit> Edits(string markdown, PlanDocument document)
    {
        List<SourceEdit> edits = [];
        Numbering numbers = document.Numbers;
        if (numbers.IsEmpty)
        {
            return edits;
        }

        foreach (Caption caption in numbers.Captions)
        {
            edits.Add(new SourceEdit(caption.Start, caption.TitleStart, LabelOf(caption) + " "));
            if (caption.TitleEnd < caption.End)
            {
                edits.Add(new SourceEdit(caption.TitleEnd, caption.End, ""));
            }
        }

        Blocks(markdown, numbers, document.Blocks, edits);
        return edits;
    }

    public static string AppendReferences(string text, string markdown, Numbering numbers)
    {
        if (numbers.References.Count == 0)
        {
            return text;
        }

        StringBuilder appended = new(text.TrimEnd());
        appended.Append("\n\n## References\n");
        foreach (ReferenceEntry entry in numbers.References)
        {
            appended.Append('\n')
                .Append(entry.Number is int number ? $"[{number}] " : "Not cited: ")
                .Append(markdown, entry.TextStart, entry.End - entry.TextStart)
                .Append('\n');
        }

        return appended.ToString();
    }

    private static string LabelOf(Caption caption) =>
        caption.Kind == CaptionKind.Figure ? Numbering.Label(caption) : Numbering.Label(caption) + ".";

    private static void Blocks(string markdown, Numbering numbers, IReadOnlyList<Block> blocks, List<SourceEdit> edits)
    {
        foreach (Block block in blocks)
        {
            switch (block)
            {
                case ParagraphBlock definitions when numbers.Defines(definitions.Start):
                    edits.Add(new SourceEdit(definitions.Start, ThroughBlankLines(markdown, definitions.End), ""));
                    break;
                case ParagraphBlock paragraph:
                    Inlines(numbers, paragraph.Inlines, edits);
                    break;
                case HeadingBlock heading:
                    Inlines(numbers, heading.Inlines, edits);
                    break;
                case ListBlock list:
                    Items(numbers, list.Items, edits);
                    break;
                case TableBlock table:
                    foreach (TableCell cell in table.Header.Concat(table.Rows.SelectMany(row => row)))
                    {
                        Inlines(numbers, cell.Inlines, edits);
                    }

                    break;
                case QuoteBlock quote:
                    Blocks(markdown, numbers, quote.Children, edits);
                    break;
                case DetailsBlock details:
                    Inlines(numbers, details.Summary, edits);
                    Blocks(markdown, numbers, details.Children, edits);
                    break;
            }
        }
    }

    private static void Items(Numbering numbers, IReadOnlyList<ListItem> items, List<SourceEdit> edits)
    {
        foreach (ListItem item in items)
        {
            Inlines(numbers, item.Inlines, edits);
            Items(numbers, item.Items, edits);
        }
    }

    private static void Inlines(Numbering numbers, IReadOnlyList<Inline> inlines, List<SourceEdit> edits)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case CitationInline citation when numbers.Citation(citation.Key) is int number:
                    edits.Add(new SourceEdit(citation.Start, citation.End, $"[{number}]"));
                    break;
                case CrossReferenceInline cross when numbers.Label(cross) is string label:
                    edits.Add(new SourceEdit(cross.Start, cross.End, label));
                    break;
                case EmphasisInline emphasis:
                    Inlines(numbers, emphasis.Children, edits);
                    break;
                case StrikeInline strike:
                    Inlines(numbers, strike.Children, edits);
                    break;
                case LinkInline link:
                    Inlines(numbers, link.Children, edits);
                    break;
            }
        }
    }

    // A removed definitions paragraph takes the blank lines after it, so no extra gap is left behind.
    private static int ThroughBlankLines(string markdown, int end)
    {
        int cursor = end;
        while (cursor < markdown.Length)
        {
            int newline = markdown.IndexOf('\n', cursor);
            int lineEnd = newline < 0 ? markdown.Length : newline + 1;
            if (!string.IsNullOrWhiteSpace(markdown[cursor..lineEnd]))
            {
                break;
            }

            cursor = lineEnd;
        }

        return cursor;
    }
}