using System.Text;

using Annotate.Markdown;
using Annotate.Plans.Application;
using Annotate.Web.Components.Review;

namespace Annotate.Web;

internal static class PlanReportBlocks
{
    public static bool Append(
        StringBuilder html,
        string source,
        IReadOnlyList<Block> blocks,
        IReadOnlyDictionary<string, string>? images = null)
    {
        int diagram = 0;
        return Append(html, source, blocks, images, ref diagram);
    }

    private static bool Append(
        StringBuilder html,
        string source,
        IReadOnlyList<Block> blocks,
        IReadOnlyDictionary<string, string>? images,
        ref int diagram)
    {
        bool any = false;
        foreach (Block block in blocks)
        {
            if (Append(html, source, block, images, ref diagram))
            {
                any = true;
            }
        }

        return any;
    }

    private static bool Append(
        StringBuilder html,
        string source,
        Block block,
        IReadOnlyDictionary<string, string>? images,
        ref int diagram)
    {
        switch (block)
        {
            case HeadingBlock heading:
                int level = Math.Clamp(heading.Level, 1, 6);
                html.Append("<h").Append(level).Append('>');
                AppendInlines(html, source, heading.Inlines, images);
                html.Append("</h").Append(level).Append('>');
                return false;
            case ParagraphBlock paragraph:
                html.Append("<p>");
                AppendInlines(html, source, paragraph.Inlines, images);
                html.Append("</p>");
                return false;
            case ListBlock list:
                AppendList(html, source, list.Items, images);
                return false;
            case CodeBlock code when code.Language.Equals("mermaid", StringComparison.OrdinalIgnoreCase):
                AppendMermaid(html, code, diagram);
                diagram++;
                return true;
            case CodeBlock code:
                string language = CodeFenceContent.Language(code);
                html.Append("<div class=\"code-block\" data-code-fence>");
                if (language.Length > 0)
                {
                    html.Append("<div class=\"code-language\">");
                    PlanReport.AppendText(html, language);
                    html.Append("</div>");
                }
                html.Append("<pre><code class=\"language-");
                PlanReport.AppendText(html, language);
                html.Append("\">");
                foreach (CodeSourceLine line in CodeFenceContent.Lines(source, code))
                {
                    PlanReport.AppendText(html, source[line.Start..line.End]);
                    if (line.HasNewline) html.Append('\n');
                }
                html.Append("</code></pre></div>");
                return false;
            case QuoteBlock quote:
                html.Append("<blockquote>");
                bool quoteDiagram = Append(html, source, quote.Children, images, ref diagram);
                html.Append("</blockquote>");
                return quoteDiagram;
            case TableBlock table:
                AppendTable(html, source, table, images);
                return false;
            case RuleBlock:
                html.Append("<hr>");
                return false;
            case DetailsBlock details:
                html.Append("<details><summary>");
                AppendInlines(html, source, details.Summary, images);
                html.Append("</summary>");
                bool detailsDiagram = Append(html, source, details.Children, images, ref diagram);
                html.Append("</details>");
                return detailsDiagram;
            default:
                throw new InvalidOperationException($"Block {block.GetType().Name} was not recognised.");
        }
    }

    private static void AppendMermaid(StringBuilder html, CodeBlock code, int index)
    {
        html.Append("<div class=\"mermaid-block\" data-mermaid><div class=\"mermaid-actions\">");
        html.Append("<button type=\"button\" class=\"btn btn-quiet btn-sm\" data-mermaid-enlarge hidden>Enlarge</button>");
        html.Append("</div><div class=\"mermaid-canvas\" data-mermaid-canvas aria-label=\"Mermaid diagram\"></div>");
        html.Append("<p class=\"mermaid-error\" data-mermaid-error hidden></p><details class=\"mermaid-source\"><summary>Mermaid source</summary><pre><code data-block-index=\"");
        html.Append(index);
        html.Append("\">");
        PlanReport.AppendText(html, code.Body);
        html.Append("</code></pre></details><pre class=\"visually-hidden\" data-mermaid-body>");
        PlanReport.AppendText(html, code.Body);
        html.Append("</pre></div>");
    }

    private static void AppendList(
        StringBuilder html,
        string source,
        IReadOnlyList<ListItem> items,
        IReadOnlyDictionary<string, string>? images)
    {
        bool ordered = ListMarkers.Ordered(items);
        html.Append(ordered ? "<ol>" : "<ul>");
        foreach (ListItem item in items)
        {
            html.Append("<li>");
            if (item.Checked is bool done)
            {
                html.Append(done
                    ? "<input type=\"checkbox\" disabled checked>"
                    : "<input type=\"checkbox\" disabled>");
            }

            AppendInlines(html, source, item.Inlines, images);
            if (item.Items.Count > 0)
            {
                AppendList(html, source, item.Items, images);
            }

            html.Append("</li>");
        }

        html.Append(ordered ? "</ol>" : "</ul>");
    }

    private static void AppendTable(
        StringBuilder html,
        string source,
        TableBlock table,
        IReadOnlyDictionary<string, string>? images)
    {
        html.Append("<div class=\"table-wrap\"><table><thead><tr>");
        for (int index = 0; index < table.Header.Count; index++)
        {
            AppendCell(html, source, "th", table.Header[index], Alignment(table, index), images);
        }

        html.Append("</tr></thead><tbody>");
        foreach (IReadOnlyList<TableCell> row in table.Rows)
        {
            html.Append("<tr>");
            for (int index = 0; index < row.Count; index++)
            {
                AppendCell(html, source, "td", row[index], Alignment(table, index), images);
            }

            html.Append("</tr>");
        }

        html.Append("</tbody></table></div>");
    }

    private static void AppendCell(
        StringBuilder html,
        string source,
        string tag,
        TableCell cell,
        ColumnAlignment alignment,
        IReadOnlyDictionary<string, string>? images)
    {
        html.Append('<').Append(tag);
        if (alignment != ColumnAlignment.None)
        {
            html.Append(" align=\"");
            html.Append(alignment switch
            {
                ColumnAlignment.Left => "left",
                ColumnAlignment.Center => "center",
                ColumnAlignment.Right => "right",
                _ => "left",
            });
            html.Append('"');
        }

        html.Append('>');
        AppendInlines(html, source, cell.Inlines, images);
        html.Append("</").Append(tag).Append('>');
    }

    private static ColumnAlignment Alignment(TableBlock table, int index) =>
        index < table.Alignments.Count ? table.Alignments[index] : ColumnAlignment.None;

    private static void AppendInlines(
        StringBuilder html,
        string source,
        IReadOnlyList<Inline> inlines,
        IReadOnlyDictionary<string, string>? images)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case TextInline text:
                    PlanReport.AppendText(html, SourceSlice.Read(source, text.Start, text.End));
                    break;
                case CodeInline span:
                    int ticks = CodeTicks.Width(source, span);
                    html.Append("<code>");
                    PlanReport.AppendText(html, SourceSlice.Read(source, span.Start + ticks, span.End - ticks));
                    html.Append("</code>");
                    break;
                case EmphasisInline emphasis:
                    html.Append(emphasis.Level >= 2 ? "<strong>" : "<em>");
                    AppendInlines(html, source, emphasis.Children, images);
                    html.Append(emphasis.Level >= 2 ? "</strong>" : "</em>");
                    break;
                case StrikeInline strike:
                    html.Append("<del>");
                    AppendInlines(html, source, strike.Children, images);
                    html.Append("</del>");
                    break;
                case LinkInline link when link.Destination is not null:
                    html.Append("<a href=\"");
                    PlanReport.AppendText(html, link.Destination);
                    html.Append("\">");
                    AppendInlines(html, source, link.Children, images);
                    html.Append("</a>");
                    break;
                case LinkInline link:
                    AppendInlines(html, source, link.Children, images);
                    break;
                case ImageInline image when ImageReference.IsStored(image.Destination):
                    if (images is not null && image.Destination is not null && images.TryGetValue(image.Destination, out string? src))
                    {
                        html.Append("<span class=\"image-block\"><img src=\"");
                        PlanReport.AppendText(html, src);
                        html.Append("\" alt=\"");
                        PlanReport.AppendText(html, Alt(source, image));
                        html.Append("\"></span>");
                    }

                    break;
                case ImageInline image when image.Destination is not null:
                    html.Append("<img src=\"");
                    PlanReport.AppendText(html, image.Destination);
                    html.Append("\" alt=\"");
                    PlanReport.AppendText(html, Alt(source, image));
                    html.Append("\">");
                    break;
                case ImageInline image:
                    AppendInlines(html, source, image.Children, images);
                    break;
                default:
                    throw new InvalidOperationException($"Inline {inline.GetType().Name} was not recognised.");
            }
        }
    }

    private static string Alt(string source, ImageInline image)
    {
        if (image.Children.Count == 0)
        {
            return "";
        }

        return SourceSlice.Read(source, image.Children[0].Start, image.Children[^1].End);
    }
}