using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using Annotate.Web;

namespace Annotate.Web.Tests;

public sealed class NumberingReportTests
{
    private const string Markdown =
        """
        # Study

        Caching helps [^cache] and batching [^batch]. See [@fig:flow] and [@tab:cost].

        ```mermaid
        graph LR; A-->B
        ```

        Figure: Request flow {#fig:flow}

        Table: Monthly cost {#tab:cost}
        | Store | Cost |
        | --- | --- |
        | SQLite | 0 |

        [^batch]: A. Writer, "Notes," 2019. https://example.com/notes.
        [^cache]: T. Coder, "Caching," 2020.
        [^spare]: C. Spare, "Unused," 2021.

        """;

    [Fact]
    public void TheReportShowsTheSameNumbersAsThePage()
    {
        IDocument report = new HtmlParser().ParseDocument(PlanReport.Html("Study", null, null, Markdown));
        IElement article = report.QuerySelector("article")!;

        Assert.Equal(
            ["[1]", "[2]", "Fig. 1", "Table I"],
            article.QuerySelectorAll("a.number-link").Select(link => link.TextContent));
        Assert.Equal(
            ["#ref-1", "#ref-2", "#fig-1", "#tab-1"],
            article.QuerySelectorAll("a.number-link").Select(link => link.GetAttribute("href")));
        Assert.Equal("fig-1", article.QuerySelector("[data-mermaid]")!.GetAttribute("id"));
        Assert.Equal("Fig. 1. Request flow", article.QuerySelector(".caption[data-caption='figure']")!.TextContent);
        IElement table = article.QuerySelector(".caption[data-caption='table']")!;
        Assert.Equal("tab-1", table.GetAttribute("id"));
        Assert.Equal(["TABLE I", "Monthly cost"], table.Children.Select(child => child.TextContent));
        Assert.DoesNotContain("[^", article.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("{#", article.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TheReportEndsWithTheReferencesList()
    {
        IDocument report = new HtmlParser().ParseDocument(PlanReport.Html("Study", null, null, Markdown));

        IElement references = report.QuerySelector("article > section.references")!;
        Assert.Equal("References", references.QuerySelector("h2")!.TextContent);
        IElement[] entries = [.. references.QuerySelectorAll("li")];
        Assert.Equal(["ref-1", "ref-2", null], entries.Select(entry => entry.GetAttribute("id")));
        Assert.Equal(["[1]", "[2]", "Not cited"], entries.Select(entry => entry.QuerySelector(".reference-label")!.TextContent));
        Assert.Equal("T. Coder, \"Caching,\" 2020.", entries[0].QuerySelector(".reference-text")!.TextContent);
        Assert.Equal("https://example.com/notes", entries[1].QuerySelector("a")!.GetAttribute("href"));
        Assert.Contains(".references", report.QuerySelector("head style")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AReportWithoutTheSyntaxHasNoReferences()
    {
        IDocument report = new HtmlParser().ParseDocument(PlanReport.Html("Plain", null, null, "# Plain\n\nRegex [^abc] stays.\n"));

        Assert.Null(report.QuerySelector("section.references"));
        Assert.Equal("Regex [^abc] stays.", report.QuerySelector("article p")!.TextContent);
    }
}