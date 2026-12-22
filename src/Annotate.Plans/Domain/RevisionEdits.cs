using Annotate.Markdown;
using Annotate.Plans.Application;

namespace Annotate.Plans.Domain;

internal static class RevisionEdits
{
    /// <summary>Applies the edits in order, each to the text the edits before it left.</summary>
    public static (string Markdown, string? Error) Apply(string parent, IReadOnlyList<TextEdit> edits)
    {
        string markdown = parent;
        for (int index = 0; index < edits.Count; index++)
        {
            string oldText = edits[index].OldText ?? "";
            if (oldText.Length == 0)
            {
                return ("", $"Edit {index + 1}: oldText is empty. Copy the text to replace from the previous revision.");
            }

            int at = markdown.IndexOf(oldText, StringComparison.Ordinal);
            if (at < 0)
            {
                return ("", $"Edit {index + 1}: oldText was not found. Copy it exactly from the previous revision, after the edits before it, or send the full text.");
            }

            int count = Occurrences(markdown, oldText);
            if (count > 1)
            {
                return ("", $"Edit {index + 1}: oldText occurs {count} times. Add surrounding text until it occurs once.");
            }

            markdown = string.Concat(markdown.AsSpan(0, at), edits[index].NewText ?? "", markdown.AsSpan(at + oldText.Length));
        }

        if (markdown == parent)
        {
            return ("", "The edits change nothing. Send at least one edit that changes the text.");
        }

        if (OpenFences(markdown) > OpenFences(parent))
        {
            return ("", "The edits leave a code fence without its closing line. Keep or add the closing fence.");
        }

        return (markdown, null);
    }

    private static int Occurrences(string text, string value)
    {
        int count = 0;
        for (int at = text.IndexOf(value, StringComparison.Ordinal); at >= 0; at = text.IndexOf(value, at + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static int OpenFences(string markdown) =>
        PlanMarkdown.Parse(markdown) is ParseOutcome.Ok ok ? OpenFences(ok.Document.Blocks) : 0;

    private static int OpenFences(IReadOnlyList<Block> blocks) =>
        blocks.Sum(block => block switch
        {
            CodeBlock { Closed: false } => 1,
            QuoteBlock quote => OpenFences(quote.Children),
            DetailsBlock details => OpenFences(details.Children),
            _ => 0,
        });
}