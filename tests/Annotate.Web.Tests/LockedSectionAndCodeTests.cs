using AngleSharp.Dom;

using Annotate.Reviews.Application;
using Annotate.Web;
using Annotate.Web.Components.Browse;
using Annotate.Web.Components.Review;

using Bunit;

using Microsoft.AspNetCore.Components;

namespace Annotate.Web.Tests;

public sealed class LockedSectionAndCodeTests
{
    private const string Sections = "# Plan\n\n## Kept\n\nFirst line.\n\n- one\n\n## Open\n\nFree text.\n";

    [Fact]
    public void LockedHeadingAndTheBlocksUnderItShareOneTintedSectionWithAChip()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, Sections)
            .Add(component => component.ReviewId, "review")
            .Add(component => component.BlockKeys, (IReadOnlyList<string>)["title", "kept", "line", "list", "open", "free"])
            .Add(component => component.LockedKeys, new HashSet<string>(["kept", "line", "list"], StringComparer.Ordinal))
            .Add(component => component.ToggleLock, EventCallback.Factory.Create<string>(this, _ => { })));

        IElement section = Assert.Single(plan.FindAll("[data-locked-section]"));
        Assert.Equal(["H2", "P", "UL"], section.Children.Select(child => child.TagName));
        Assert.Contains("Kept", section.QuerySelector("h2")!.TextContent, StringComparison.Ordinal);
        IElement chip = section.QuerySelector("h2 [data-lock-chip]")!;
        Assert.Equal("Locked", chip.TextContent.Trim());
        Assert.True(chip.HasAttribute("data-annotation-extra"));
        Assert.Equal("Unlock block", section.QuerySelector("[data-lock-block]")!.GetAttribute("aria-label"));
        Assert.Single(plan.FindAll("[data-lock-chip]"));
        Assert.Null(plan.FindAll("h2")[1].Closest("[data-locked-section]"));
    }

    [Fact]
    public void InlineCodeHidesItsBackticksButKeepsThemInTheMeasuredText()
    {
        using BunitContext context = new();
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, "Run ``a`b`` now.\n"));

        IElement code = plan.Find("code");
        Assert.Equal("``a`b``", code.TextContent);
        Assert.Equal(("4", "11"), (code.GetAttribute("data-seg-start"), code.GetAttribute("data-seg-end")));
        IElement[] ticks = [.. code.QuerySelectorAll("[data-code-tick]")];
        Assert.Equal(["``", "``"], ticks.Select(tick => tick.TextContent));
        Assert.All(ticks, tick =>
        {
            Assert.Contains("visually-hidden", tick.ClassName, StringComparison.Ordinal);
            Assert.Equal("true", tick.GetAttribute("aria-hidden"));
            Assert.False(tick.HasAttribute("data-annotation-extra"));
        });
    }

    [Fact]
    public void AnAnnotationOverCodeTextMarksOnlyThatTextAtItsSourceOffsets()
    {
        using BunitContext context = new();
        Annotation note = new("note", AnnotationKind.Comment, "foo", "Rename", null, 0, 5, 8, "");
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, "Use `foo` here.\n")
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[note]));

        IElement mark = plan.Find("code mark");
        IElement marked = mark.QuerySelector("[data-seg-start]")!;
        Assert.Equal(("5", "8", "foo"), (marked.GetAttribute("data-seg-start"), marked.GetAttribute("data-seg-end"), marked.TextContent));
        Assert.Null(mark.Closest("[data-code-tick]"));
        Assert.Equal("`foo`", plan.Find("code").TextContent);
    }

    [Fact]
    public void SuggestedTextAfterCodeStaysVisible()
    {
        using BunitContext context = new();
        Annotation replace = new("swap", AnnotationKind.Replacement, "`foo`", null, "`bar`", 0, 4, 9, "");
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, "Use `foo` here.\n")
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[replace]));

        IElement suggestion = plan.Find("ins.annotation-add");
        Assert.Equal("`bar`", suggestion.TextContent);
        Assert.Null(suggestion.Closest("[data-code-tick], .visually-hidden"));
        Assert.Equal(["`", "`"], plan.FindAll("[data-code-tick]").Select(tick => tick.TextContent));
    }

    [Fact]
    public void DownloadedReportShowsInlineCodeWithoutBackticks()
    {
        string html = PlanReport.Html(null, null, null, "Run ``a`b`` now.\n");

        Assert.Contains("<code>a`b</code>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ContentsLabelDropsTheBackticksOfInlineCode()
    {
        using BunitContext context = new();
        IRenderedComponent<ContentsNav> nav = context.Render<ContentsNav>(parameters => parameters
            .Add(component => component.Markdown, "# Use `assess.yml` and ``a`b``\n"));

        Assert.Equal("Use assess.yml and a`b", nav.Find("[data-contents] a").TextContent);
    }
}