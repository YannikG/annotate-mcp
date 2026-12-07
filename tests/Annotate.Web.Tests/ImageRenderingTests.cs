using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using Annotate.Plans.Application;
using Annotate.Web;
using Annotate.Web.Components.Review;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class ImageRenderingTests
{
    [Fact]
    public void StoredImageIsCenteredAndEnlargeSitsOutsideTheSource()
    {
        string id = Guid.NewGuid().ToString();
        string markdown = $"# Plan\n\n![Floor plan](annotate-image:{id}/2)\n\nSee ![mark](https://example.com/a.png).\n";
        using BunitContext context = new();
        IRenderedComponent<PlanText> page = context.Render<PlanText>(parameters => parameters.Add(component => component.Markdown, markdown));

        IElement block = page.Find("[data-image]");
        Assert.Equal("image-block", block.ClassName);
        Assert.Equal($"/images/{id}/2", block.QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal("Floor plan", block.QuerySelector("img")!.GetAttribute("alt"));
        IElement enlarge = block.QuerySelector("[data-image-enlarge]")!;
        Assert.Equal("Enlarge", enlarge.TextContent);
        Assert.Null(enlarge.Closest("[data-block-index]"));
        Assert.Null(block.QuerySelector("img")!.Closest("[data-block-index]"));

        IElement remote = page.Find("img[src='https://example.com/a.png']");
        Assert.Null(remote.Closest("[data-image]"));
        Assert.DoesNotContain("data-image-enlarge", remote.ParentElement!.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void AMixedCaseStoredReferenceRendersAsTheStoredImage()
    {
        string id = Guid.NewGuid().ToString();
        using BunitContext context = new();
        IRenderedComponent<PlanText> page = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, $"![Floor plan](Annotate-Image:{id}/2)\n"));

        Assert.Equal($"/images/{id}/2", page.Find("[data-image] img").GetAttribute("src"));
    }

    [Fact]
    public void ReportInlinesTheImageWithoutTheViewer()
    {
        string destination = ImageReference.Reference(Guid.NewGuid().ToString(), 1);
        string markdown = $"# Plan\n\n![Floor plan]({destination})\n\n```mermaid\ngraph TD\nA-->B\n```\n";
        Dictionary<string, string> images = new() { [destination] = "data:image/png;base64,aaaa" };

        string html = PlanReport.Html("Storage", null, null, markdown, images: images);
        IDocument document = new HtmlParser().ParseDocument(html);
        IElement image = document.QuerySelector(".image-block img")!;
        Assert.Equal("data:image/png;base64,aaaa", image.GetAttribute("src"));
        Assert.Equal("Floor plan", image.GetAttribute("alt"));
        Assert.Empty(document.QuerySelectorAll("[data-image-enlarge], [data-image-viewer]"));
        Assert.Contains("data-diagram-viewer", html, StringComparison.Ordinal);

        string imageOnly = PlanReport.Html("Storage", null, null, $"![Floor plan]({destination})\n", images: images);
        Assert.Contains("data:image/png;base64,aaaa", imageOnly, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", imageOnly, StringComparison.Ordinal);
        Assert.DoesNotContain("data-image-enlarge", imageOnly, StringComparison.Ordinal);
    }
}