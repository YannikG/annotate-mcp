using Annotate.Markdown;

namespace Annotate.Plans.Application;

/// <summary>A level-1 heading and everything up to the next one, or the text before the first.</summary>
internal sealed record MarkdownSection(
    string Title,
    bool Preamble,
    string Text,
    int FirstLine,
    IReadOnlySet<string> Keys,
    IReadOnlySet<string> Hashes);

internal static class MarkdownSections
{
    public const string PreambleTitle = "Preamble";

    public static IReadOnlyList<MarkdownSection> Split(ComparedRevision revision)
    {
        string markdown = revision.Markdown;
        List<(int Start, string Title)> headings = PlanMarkdown.Parse(markdown) is ParseOutcome.Ok ok
            ? ok.Document.Blocks.OfType<HeadingBlock>()
                .Where(heading => heading.Level == 1)
                .Select(heading => (heading.Start, heading.Text))
                .ToList()
            : [];
        List<MarkdownSection> sections = [];
        int first = headings.Count == 0 ? markdown.Length : headings[0].Start;
        if (!string.IsNullOrWhiteSpace(markdown[..first]))
        {
            sections.Add(Section(revision, PreambleTitle, true, 0, first));
        }

        for (int index = 0; index < headings.Count; index++)
        {
            int end = index + 1 < headings.Count ? headings[index + 1].Start : markdown.Length;
            sections.Add(Section(revision, headings[index].Title, false, headings[index].Start, end));
        }

        return sections;
    }

    public static string[] Lines(string text) =>
        text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();

    private static MarkdownSection Section(ComparedRevision revision, string title, bool preamble, int start, int end)
    {
        string markdown = revision.Markdown;
        RevisionBlock[] body = revision.Blocks
            .Where(block => block.Start >= start && block.Start < end && (preamble || block.Start != start))
            .ToArray();
        return new MarkdownSection(
            title,
            preamble,
            markdown[start..end].TrimEnd('\r', '\n'),
            1 + markdown.AsSpan(0, start).Count('\n'),
            body.Select(block => block.Key).ToHashSet(StringComparer.Ordinal),
            body.Select(block => block.ContentHash).ToHashSet(StringComparer.Ordinal));
    }
}