using AngleSharp.Dom;

using Annotate.Web.Components.Ui;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class SelectTests
{
    private static readonly SelectOption[] Options =
        [new("v1", "v1 · Approved"), new("v2", "v2 · Pending"), new("v3", "v3 · No review")];

    [Fact]
    public void ClosedSelectShowsTheCurrentValueAsALabelledButton()
    {
        using BunitContext context = new();
        var select = Render(context);

        IElement trigger = select.Find("[data-select-trigger]");
        Assert.Equal("v2 · Pending", trigger.TextContent.Trim());
        Assert.Equal("listbox", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        IElement label = select.Find(".select-label");
        Assert.Equal("Revision", label.TextContent);
        Assert.Equal($"{label.Id} {trigger.Id}", trigger.GetAttribute("aria-labelledby"));
        Assert.Empty(select.FindAll("[role='listbox']"));
    }

    [Fact]
    public async Task EscapeInAnOpenSelectClosesOnlyTheListInsideADialog()
    {
        using BunitContext context = new();
        int closes = 0;
        IRenderedComponent<Dialog> dialog = context.Render<Dialog>(parameters => parameters
            .Add(component => component.LabelledBy, "title")
            .Add(component => component.Close, () => closes++)
            .AddChildContent<Select>(select => select
                .Add(component => component.Label, "Move to")
                .Add(component => component.Value, "v1")
                .Add(component => component.Options, Options)));

        await dialog.Find("[data-select-trigger]").ClickAsync();
        Assert.NotNull(dialog.Find("[role='listbox']"));
        await dialog.Find("[data-select-trigger]").KeyDownAsync("Escape");

        Assert.Empty(dialog.FindAll("[role='listbox']"));
        Assert.Equal(0, closes);

        await dialog.Find("[data-select-trigger]").KeyDownAsync("Escape");
        Assert.Equal(1, closes);
    }

    [Fact]
    public async Task OpeningListsAllOptions()
    {
        using BunitContext context = new();
        var select = Render(context);

        await select.Find("[data-select-trigger]").ClickAsync();

        IElement trigger = select.Find("[data-select-trigger]");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        IElement list = select.Find("[role='listbox']");
        Assert.Equal(
            ["v1 · Approved", "v2 · Pending", "v3 · No review"],
            list.QuerySelectorAll("[role='option']").Select(option => option.TextContent.Trim()));
        IElement current = list.QuerySelector("[aria-selected='true']")!;
        Assert.Equal("v2 · Pending", current.TextContent.Trim());
        Assert.Equal(current.Id, trigger.GetAttribute("aria-activedescendant"));
    }

    [Fact]
    public async Task ChoosingAnOptionRaisesTheValueAndCloses()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var select = Render(context, chosen.Add);

        await select.Find("[data-select-trigger]").ClickAsync();
        await select.FindAll("[role='option']")[2].ClickAsync();

        Assert.Equal(["v3"], chosen);
        Assert.Empty(select.FindAll("[role='listbox']"));
        Assert.Equal("false", select.Find("[data-select-trigger]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task ArrowKeysMoveTheSelectionWhileOpen()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var select = Render(context, chosen.Add);

        await select.Find("[data-select-trigger]").ClickAsync();
        await select.Find("[data-select-trigger]").KeyDownAsync("ArrowDown");

        Assert.Equal(["v3"], chosen);
        IElement trigger = select.Find("[data-select-trigger]");
        Assert.NotEmpty(select.FindAll("[role='listbox']"));
        IElement active = select.FindAll("[role='option']")[2];
        Assert.Equal(active.Id, trigger.GetAttribute("aria-activedescendant"));
    }

    [Fact]
    public async Task EscapeClosesWithoutChangingTheValue()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var select = Render(context, chosen.Add);

        await select.Find("[data-select-trigger]").ClickAsync();
        await select.Find("[data-select-trigger]").KeyDownAsync("Escape");

        Assert.Empty(chosen);
        Assert.Empty(select.FindAll("[role='listbox']"));
    }

    [Fact]
    public async Task BackdropClosesWithoutChangingTheValue()
    {
        using BunitContext context = new();
        List<string> chosen = [];
        var select = Render(context, chosen.Add);

        await select.Find("[data-select-trigger]").ClickAsync();
        await select.Find("[data-select-dismiss]").ClickAsync();

        Assert.Empty(chosen);
        Assert.Empty(select.FindAll("[role='listbox']"));
    }

    [Fact]
    public void ExtraAttributesSplatOntoTheWrapper()
    {
        using BunitContext context = new();
        var select = context.Render<Select>(parameters => parameters
            .Add(component => component.Label, "Revision")
            .Add(component => component.Value, "v2")
            .Add(component => component.Options, Options)
            .AddUnmatched("data-revision", ""));

        Assert.NotNull(select.Find(".select[data-revision]"));
    }

    [Fact]
    public async Task CompactTriggerShowsItsOwnTextAndHidesTheLabelOnlyVisually()
    {
        using BunitContext context = new();
        var select = context.Render<Select>(parameters => parameters
            .Add(component => component.Label, "Revision")
            .Add(component => component.Value, "v2")
            .Add(component => component.Options, Options)
            .Add(component => component.ValueText, "v2")
            .Add(component => component.LabelHidden, true));

        Assert.Equal("v2", select.Find(".select-value").TextContent.Trim());
        AngleSharp.Dom.IElement label = select.Find(".select-label");
        Assert.Equal("Revision", label.TextContent.Trim());
        Assert.Contains("visually-hidden", label.ClassName, StringComparison.Ordinal);
        Assert.Contains(label.Id!, select.Find("[data-select-trigger]").GetAttribute("aria-labelledby"), StringComparison.Ordinal);

        await select.Find("[data-select-trigger]").ClickAsync();

        Assert.Equal(Options.Select(option => option.Label), select.FindAll("[role='option']").Select(option => option.TextContent.Trim()));
    }

    private static IRenderedComponent<Select> Render(BunitContext context, Action<string>? onChange = null) =>
        context.Render<Select>(parameters => parameters
            .Add(component => component.Label, "Revision")
            .Add(component => component.Value, "v2")
            .Add(component => component.Options, Options)
            .Add(component => component.ValueChanged, value => onChange?.Invoke(value)));
}