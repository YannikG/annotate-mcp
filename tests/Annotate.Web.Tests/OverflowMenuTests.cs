using AngleSharp.Dom;

using Annotate.Web.Components.Ui;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class OverflowMenuTests
{
    private static readonly MenuItem[] Items =
        [new("archive", "Archive"), new("delete", "Delete", Destructive: true)];

    [Fact]
    public void ClosedMenuIsAnIconTriggerWithHiddenItems()
    {
        using BunitContext context = new();
        var menu = Render(context);

        IElement trigger = menu.Find("[data-overflow-trigger]");
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Contains("btn-icon", trigger.ClassName, StringComparison.Ordinal);
        IElement list = menu.Find("[role='menu']");
        Assert.True(list.HasAttribute("hidden"));
        Assert.Equal(trigger.GetAttribute("aria-controls"), list.Id);
        Assert.Equal(["Archive", "Delete"], menu.FindAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
        Assert.NotNull(menu.Find("[role='menuitem'][data-archive]"));
        Assert.Equal("true", menu.Find("[data-delete]").GetAttribute("data-destructive"));
        Assert.Empty(menu.FindAll("[data-overflow-dismiss]"));
    }

    [Fact]
    public async Task ClickOpensAndChoosingAnItemClosesAndRaisesItsKey()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var menu = Render(context, chosen.Add);

        await menu.Find("[data-overflow-trigger]").ClickAsync();
        Assert.Equal("true", menu.Find("[data-overflow-trigger]").GetAttribute("aria-expanded"));
        Assert.False(menu.Find("[role='menu']").HasAttribute("hidden"));

        await menu.Find("[data-delete]").ClickAsync();

        Assert.Equal(["delete"], chosen);
        Assert.Equal("false", menu.Find("[data-overflow-trigger]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task ArrowKeysMoveTheActiveItemAndEnterActivatesIt()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var menu = Render(context, chosen.Add);
        IElement Trigger() => menu.Find("[data-overflow-trigger]");

        await Trigger().ClickAsync();
        Assert.Equal(menu.Find("[data-archive]").Id, Trigger().GetAttribute("aria-activedescendant"));

        await Trigger().KeyDownAsync("ArrowDown");
        Assert.Equal(menu.Find("[data-delete]").Id, Trigger().GetAttribute("aria-activedescendant"));
        Assert.Equal("true", menu.Find("[data-delete]").GetAttribute("data-active"));

        await Trigger().KeyDownAsync("ArrowDown");
        Assert.Equal(menu.Find("[data-archive]").Id, Trigger().GetAttribute("aria-activedescendant"));

        await Trigger().KeyDownAsync("ArrowUp");
        await Trigger().KeyDownAsync("Enter");
        // The native click that follows Enter on a button must not reopen the menu.
        await Trigger().ClickAsync();

        Assert.Equal(["delete"], chosen);
        Assert.Equal("false", Trigger().GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task ArrowDownOpensAClosedMenu()
    {
        using BunitContext context = new();
        var menu = Render(context);

        await menu.Find("[data-overflow-trigger]").KeyDownAsync("ArrowDown");

        Assert.Equal("true", menu.Find("[data-overflow-trigger]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task EscapeAndTheBackdropCloseWithoutChoosing()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var menu = Render(context, chosen.Add);
        IElement Trigger() => menu.Find("[data-overflow-trigger]");

        await Trigger().ClickAsync();
        await Trigger().KeyDownAsync("Escape");
        Assert.Equal("false", Trigger().GetAttribute("aria-expanded"));

        await Trigger().ClickAsync();
        await menu.Find("[data-overflow-dismiss]").ClickAsync();
        Assert.Equal("false", Trigger().GetAttribute("aria-expanded"));
        Assert.Empty(chosen);
    }

    private static IRenderedComponent<OverflowMenu> Render(BunitContext context, Action<string>? chosen = null) =>
        context.Render<OverflowMenu>(parameters => parameters
            .Add(component => component.Items, Items)
            .Add(component => component.Selected, chosen ?? (_ => { })));
}