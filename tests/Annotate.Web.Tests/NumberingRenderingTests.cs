using AngleSharp.Dom;

using Annotate.Reviews.Application;
using Annotate.Web.Components.Browse;
using Annotate.Web.Components.Review;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class NumberingRenderingTests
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

        """;

    [Fact]
    public void ACitationShowsItsNumberAndKeepsItsSourceHidden()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = Render(context, Markdown);

        IElement[] citations = [.. plan.FindAll("[data-citation]")];
        Assert.Equal(["[1]", "[2]"], citations.Select(citation => citation.QuerySelector("[data-ref-link]")!.TextContent));
        IElement first = citations[0];
        int start = Markdown.IndexOf("[^cache]", StringComparison.Ordinal);
        Assert.Equal((start.ToString(), (start + "[^cache]".Length).ToString()), (first.GetAttribute("data-seg-start"), first.GetAttribute("data-seg-end")));
        IElement hidden = first.QuerySelector("[data-hidden-source]")!;
        Assert.Equal("[^cache]", hidden.TextContent);
        Assert.Contains("visually-hidden", hidden.ClassName, StringComparison.Ordinal);
        IElement link = first.QuerySelector("[data-ref-link]")!;
        Assert.True(link.HasAttribute("data-annotation-extra"));
        Assert.Equal("/#ref-1", link.GetAttribute("href"));
    }

    [Fact]
    public void CrossReferencesShowFigAndTableRoman()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = Render(context, Markdown);

        IElement[] crosses = [.. plan.FindAll("[data-cross-reference]")];
        Assert.Equal(["Fig. 1", "Table I"], crosses.Select(cross => cross.QuerySelector("[data-ref-link]")!.TextContent));
        Assert.Equal(["/#fig-1", "/#tab-1"], crosses.Select(cross => cross.QuerySelector("[data-ref-link]")!.GetAttribute("href")));
        Assert.Equal("[@fig:flow]", crosses[0].QuerySelector("[data-hidden-source]")!.TextContent);
    }

    [Fact]
    public void AFigureCaptionSitsBelowItsDiagramAndATableTitleAboveItsTable()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = Render(context, Markdown);

        IElement diagram = plan.Find("[data-mermaid]");
        Assert.Equal("fig-1", diagram.GetAttribute("id"));
        IElement figure = diagram.NextElementSibling!;
        Assert.Equal("figure", figure.GetAttribute("data-caption"));
        Assert.Equal("Fig. 1.", figure.QuerySelector("[data-caption-label]")!.TextContent.Trim());
        Assert.Equal("Figure: ", figure.QuerySelector("[data-hidden-source]")!.TextContent);
        Assert.Equal(" {#fig:flow}", figure.QuerySelectorAll("[data-hidden-source]")[1].TextContent);
        Assert.Contains("Request flow", figure.TextContent, StringComparison.Ordinal);

        IElement table = plan.Find("[data-caption='table']");
        Assert.Equal("tab-1", table.GetAttribute("id"));
        Assert.Equal("TABLE I", table.QuerySelector("[data-caption-label]")!.TextContent.Trim());
        Assert.Contains("table-wrap", table.NextElementSibling!.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void DefinitionsRenderOnlyInTheReferencesListInCitationOrder()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = Render(context, Markdown);

        Assert.DoesNotContain(plan.FindAll("[data-plan] > p"), paragraph => paragraph.TextContent.Contains("Writer", StringComparison.Ordinal));
        IElement references = plan.Find("[data-references]");
        Assert.Equal("references", references.GetAttribute("id"));
        Assert.Equal("References", references.QuerySelector("h2")!.TextContent);
        IElement[] entries = [.. references.QuerySelectorAll("[data-reference]")];
        Assert.Equal(["ref-1", "ref-2"], entries.Select(entry => entry.GetAttribute("id")));
        Assert.Equal(["[1]", "[2]"], entries.Select(entry => entry.QuerySelector("[data-reference-label]")!.TextContent));
        Assert.True(entries[0].QuerySelector("[data-reference-label]")!.HasAttribute("data-annotation-extra"));
        Assert.Contains("T. Coder", entries[0].TextContent, StringComparison.Ordinal);
        IElement url = entries[1].QuerySelector("a[href]")!;
        Assert.Equal("https://example.com/notes", url.GetAttribute("href"));
        IElement text = entries[1].QuerySelector("[data-seg-start]:not([data-hidden-source])")!;
        Assert.Equal("6", text.GetAttribute("data-block-index"));
    }

    [Fact]
    public void AnAnnotationOnAReferenceEntryMarksItInTheReferencesList()
    {
        int start = Markdown.IndexOf("T. Coder", StringComparison.Ordinal);
        Annotation note = new("note", AnnotationKind.Comment, "T. Coder", "Add a DOI", null, 6, start, start + "T. Coder".Length, "");
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, Markdown)
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[note]));

        IElement mark = plan.Find("[data-references] mark");
        Assert.Equal("T. Coder", mark.TextContent.Trim());
    }

    [Fact]
    public void AnAnnotationOnOnlyACitationMarksItsVisibleNumber()
    {
        int start = Markdown.IndexOf("[^cache]", StringComparison.Ordinal);
        Annotation note = new("note", AnnotationKind.Deletion, "[^cache]", null, null, 1, start, start + 8, "");
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, Markdown)
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[note]));

        IElement mark = plan.FindAll("[data-citation] mark.annotation-mark").Single(found => found.QuerySelector("[data-ref-link]") is not null);
        Assert.Equal("Deletion", mark.GetAttribute("data-annotation-kinds"));
        Assert.Equal("[1]", mark.TextContent);
    }

    [Fact]
    public void AnUnresolvedCitationStaysItsSourceText()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = Render(context, "Regex [^abc] and [@fig:none] stay.\n");

        Assert.Empty(plan.FindAll("[data-citation], [data-cross-reference], [data-references]"));
        Assert.Equal("Regex [^abc] and [@fig:none] stay.", plan.Find("p").TextContent);
    }

    [Fact]
    public void ContentsListTheReferencesSection()
    {
        using BunitContext context = new();
        IRenderedComponent<ContentsNav> nav = context.Render<ContentsNav>(parameters => parameters
            .Add(component => component.Markdown, Markdown));

        IElement last = nav.FindAll("[data-contents] a")[^1];
        Assert.Equal("References", last.TextContent);
        Assert.Equal("/#references", last.GetAttribute("href"));
    }

    private static IRenderedComponent<PlanText> Render(BunitContext context, string markdown) =>
        context.Render<PlanText>(parameters => parameters.Add(component => component.Markdown, markdown));
}