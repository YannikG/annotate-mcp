using AngleSharp.Dom;

using Annotate.Web.Components.Ui;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class ButtonTests
{
    [Fact]
    public void HrefRendersALinkWithTheButtonClasses()
    {
        using BunitContext context = new();
        var button = context.Render<Button>(parameters => parameters
            .Add(component => component.Href, "/review/r1")
            .Add(component => component.Variant, ButtonVariant.Primary)
            .AddUnmatched("data-continue-review", true)
            .AddChildContent("Continue review"));

        IElement link = button.Find("a");
        Assert.Equal("/review/r1", link.GetAttribute("href"));
        Assert.Equal("btn btn-primary", link.ClassName);
        Assert.True(link.HasAttribute("data-continue-review"));
        Assert.Empty(button.FindAll("button"));
    }

    [Fact]
    public void SmallAndIconAddTheirModifiersBeforeExtraClasses()
    {
        using BunitContext context = new();
        var button = context.Render<Button>(parameters => parameters
            .Add(component => component.Variant, ButtonVariant.Quiet)
            .Add(component => component.Small, true)
            .Add(component => component.Icon, true)
            .AddUnmatched("class", "icon-delete"));

        Assert.Equal("btn btn-quiet btn-sm btn-icon icon-delete", button.Find("button").ClassName);
    }
}