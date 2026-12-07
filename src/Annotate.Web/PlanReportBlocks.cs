using System.Text;

using Annotate.Markdown;
using Annotate.Plans.Application;
using Annotate.Web.Components.Review;

namespace Annotate.Web;

internal static class PlanReportBlocks
{
    /// <summary>Appends the revision's blocks and, when it defines references, the References list.</summary>
    public static bool Append(
        StringBuilder html,
        string source,
        PlanDocument document,
        IReadOnlyDictionary<string, string>? images = null)
    {
        Report report = new(source, images, document.Numbers);
        int diagram = 0;
        bool diagrams = Append(html, report, document.Blocks, ref diagram);
        AppendReferences(html, report);
        return diagrams;
    }

    private static bool Append(StringBuilder html, Report report, IReadOnlyList<Block> blocks, ref int diagram)
    {
        bool any = false;
        foreach (Block block in blocks)
        {
            if (Append(html, report, block, ref diagram))
            {
                any = true;
            }
        }

        return any;
    }

    private static bool Append(StringBuilder html, Report report, Block block, ref int diagram)
    {
        string source = report.Source;
        switch (block)
        {
            case HeadingBlock heading:
                int level = Math.Clamp(heading.Level, 1, 6);
                html.Append("<h").Append(level).Append('>');
                AppendInlines(html, report, heading.Inlines);
                html.Append("</h").Append(level).Append('>');
                return false;
            case ParagraphBlock definitions when report.Numbers.Defines(definitions.Start):
                return false;
            case ParagraphBlock captioned when report.Numbers.CaptionAt(captioned.Start) is Caption caption:
                AppendCaption(html, report, caption);
                return false;
            case ParagraphBlock paragraph:
                html.Append("<p").Append(FigureId(report, paragraph)).Append('>');
                AppendInlines(html, report, paragraph.Inlines);
                html.Append("</p>");
                return false;
            case ListBlock list:
                AppendList(html, report, list.Items);
                return false;
            case CodeBlock code when code.Language.Equals("mermaid", StringComparison.OrdinalIgnoreCase):
                AppendMermaid(html, code, diagram, FigureId(report, code));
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
                bool quoteDiagram = Append(html, report, quote.Children, ref diagram);
                html.Append("</blockquote>");
                return quoteDiagram;
            case TableBlock table:
                AppendTable(html, report, table);
                return false;
            case RuleBlock:
                html.Append("<hr>");
                return false;
            case DetailsBlock details:
                html.Append("<details><summary>");
                AppendInlines(html, report, details.Summary);
                html.Append("</summary>");
                bool detailsDiagram = Append(html, report, details.Children, ref diagram);
                html.Append("</details>");
                return detailsDiagram;
            default:
                throw new InvalidOperationException($"Block {block.GetType().Name} was not recognised.");
        }
    }

    private static string FigureId(Report report, Block block) =>
        report.Numbers.FigureAt(block.Start) is Caption figure ? $" id=\"{NumberAnchors.Figure(figure.Number)}\"" : "";

    private static void AppendCaption(StringBuilder html, Report report, Caption caption)
    {
        bool figure = caption.Kind == CaptionKind.Figure;
        html.Append("<p class=\"caption\" data-caption=\"").Append(figure ? "figure" : "table").Append('"');
        if (!figure)
        {
            html.Append(" id=\"").Append(NumberAnchors.Table(caption.Number)).Append('"');
        }

        html.Append("><span class=\"caption-label\">");
        PlanReport.AppendText(html, figure ? Numbering.Label(caption) + " " : Numbering.Label(caption));
        html.Append("</span>");
        if (!figure)
        {
            html.Append("<span class=\"caption-title\">");
        }

        AppendInlines(html, report, caption.Title);
        html.Append(figure ? "</p>" : "</span></p>");
    }

    private static void AppendReferences(StringBuilder html, Report report)
    {
        if (report.Numbers.References.Count == 0)
        {
            return;
        }

        html.Append("<section class=\"references\" id=\"").Append(NumberAnchors.Section)
            .Append("\" aria-labelledby=\"references-heading\"><h2 id=\"references-heading\">References</h2><ol class=\"reference-list\">");
        foreach (ReferenceEntry entry in report.Numbers.References)
        {
            html.Append("<li class=\"reference\"");
            if (entry.Number is int number)
            {
                html.Append(" id=\"").Append(NumberAnchors.Reference(number)).Append('"');
            }

            html.Append("><span class=\"reference-label\">");
            PlanReport.AppendText(html, entry.Number is int shown ? $"[{shown}]" : "Not cited");
            html.Append("</span><span class=\"reference-text\">");
            AppendInlines(html, report, entry.Inlines);
            html.Append("</span></li>");
        }

        html.Append("</ol></section>");
    }

    private static void AppendMermaid(StringBuilder html, CodeBlock code, int index, string id)
    {
        html.Append("<div class=\"mermaid-block\" data-mermaid").Append(id).Append("><div class=\"mermaid-actions\">");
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

    private static void AppendList(StringBuilder html, Report report, IReadOnlyList<ListItem> items)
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

            AppendInlines(html, report, item.Inlines);
            if (item.Items.Count > 0)
            {
                AppendList(html, report, item.Items);
            }

            html.Append("</li>");
        }

        html.Append(ordered ? "</ol>" : "</ul>");
    }

    private static void AppendTable(StringBuilder html, Report report, TableBlock table)
    {
        html.Append("<div class=\"table-wrap\"><table><thead><tr>");
        for (int index = 0; index < table.Header.Count; index++)
        {
            AppendCell(html, report, "th", table.Header[index], Alignment(table, index));
        }

        html.Append("</tr></thead><tbody>");
        foreach (IReadOnlyList<TableCell> row in table.Rows)
        {
            html.Append("<tr>");
            for (int index = 0; index < row.Count; index++)
            {
                AppendCell(html, report, "td", row[index], Alignment(table, index));
            }

            html.Append("</tr>");
        }

        html.Append("</tbody></table></div>");
    }

    private static void AppendCell(StringBuilder html, Report report, string tag, TableCell cell, ColumnAlignment alignment)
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
        AppendInlines(html, report, cell.Inlines);
        html.Append("</").Append(tag).Append('>');
    }

    private static ColumnAlignment Alignment(TableBlock table, int index) =>
        index < table.Alignments.Count ? table.Alignments[index] : ColumnAlignment.None;

    private static void AppendInlines(StringBuilder html, Report report, IReadOnlyList<Inline> inlines)
    {
        string source = report.Source;
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case TextInline text:
                    PlanReport.AppendText(html, SourceSlice.Read(source, text.Start, text.End));
                    break;
                case CitationInline citation when report.Numbers.Citation(citation.Key) is int number:
                    AppendNumberLink(html, NumberAnchors.Reference(number), $"[{number}]");
                    break;
                case CrossReferenceInline cross when report.Numbers.Label(cross) is string label:
                    AppendNumberLink(html, NumberAnchors.Of(cross.Kind, report.Numbers.Target(cross)!.Value), label);
                    break;
                case CitationInline or CrossReferenceInline:
                    PlanReport.AppendText(html, SourceSlice.Read(source, inline.Start, inline.End));
                    break;
                case CodeInline span:
                    int ticks = CodeTicks.Width(source, span);
                    html.Append("<code>");
                    PlanReport.AppendText(html, SourceSlice.Read(source, span.Start + ticks, span.End - ticks));
                    html.Append("</code>");
                    break;
                case EmphasisInline emphasis:
                    html.Append(emphasis.Level >= 2 ? "<strong>" : "<em>");
                    AppendInlines(html, report, emphasis.Children);
                    html.Append(emphasis.Level >= 2 ? "</strong>" : "</em>");
                    break;
                case StrikeInline strike:
                    html.Append("<del>");
                    AppendInlines(html, report, strike.Children);
                    html.Append("</del>");
                    break;
                case LinkInline link when link.Destination is not null:
                    html.Append("<a href=\"");
                    PlanReport.AppendText(html, link.Destination);
                    html.Append("\">");
                    AppendInlines(html, report, link.Children);
                    html.Append("</a>");
                    break;
                case LinkInline link:
                    AppendInlines(html, report, link.Children);
                    break;
                case ImageInline image when ImageReference.IsStored(image.Destination):
                    if (report.Images is not null && image.Destination is not null
                        && report.Images.TryGetValue(image.Destination, out string? src))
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
                    AppendInlines(html, report, image.Children);
                    break;
                default:
                    throw new InvalidOperationException($"Inline {inline.GetType().Name} was not recognised.");
            }
        }
    }

    private static void AppendNumberLink(StringBuilder html, string anchor, string label)
    {
        html.Append("<a class=\"number-link\" href=\"#").Append(anchor).Append("\">");
        PlanReport.AppendText(html, label);
        html.Append("</a>");
    }

    private static string Alt(string source, ImageInline image)
    {
        if (image.Children.Count == 0)
        {
            return "";
        }

        return SourceSlice.Read(source, image.Children[0].Start, image.Children[^1].End);
    }

    private sealed record Report(string Source, IReadOnlyDictionary<string, string>? Images, Numbering Numbers);
}