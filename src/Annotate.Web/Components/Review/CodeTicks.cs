using Annotate.Markdown;

namespace Annotate.Web.Components.Review;

/// <summary>The backtick runs that open and close an inline code span. They stay in the source offsets but are not shown.</summary>
internal static class CodeTicks
{
    public static int Width(string source, CodeInline code)
    {
        int width = 0;
        while (code.Start + width < code.End && source[code.Start + width] == '`')
        {
            width++;
        }

        // An unclosed or empty span never hides more than half of itself on each side.
        return Math.Min(width, (code.End - code.Start) / 2);
    }

    /// <summary>The heading as a reader sees it: each code span without its backticks.</summary>
    public static string Label(string source, HeadingBlock heading)
    {
        string label = heading.Text;
        foreach (CodeInline code in Codes(heading.Inlines))
        {
            int width = Width(source, code);
            label = label.Replace(source[code.Start..code.End], source[(code.Start + width)..(code.End - width)], StringComparison.Ordinal);
        }

        return label;
    }

    private static IEnumerable<CodeInline> Codes(IEnumerable<Inline> inlines)
    {
        foreach (Inline inline in inlines)
        {
            IEnumerable<CodeInline> found = inline switch
            {
                CodeInline code => [code],
                EmphasisInline emphasis => Codes(emphasis.Children),
                StrikeInline strike => Codes(strike.Children),
                LinkInline link => Codes(link.Children),
                _ => [],
            };
            foreach (CodeInline code in found)
            {
                yield return code;
            }
        }
    }
}