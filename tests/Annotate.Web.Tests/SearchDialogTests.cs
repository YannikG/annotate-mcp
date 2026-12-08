using AngleSharp.Dom;

using Annotate.Web;
using Annotate.Web.Components.Layout;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class SearchDialogTests
{
    private static readonly SearchResults Everything = new(
        [new("p1", "Kitchen", null, "/projects/p1")],
        [new("pl1", "Kitchen plan", "Kitchen", "/plans/pl1"), new("pl2", "Kitchen rollout", "Kitchen", "/plans/pl2")],
        [new("d1", "Kitchen notes", "Kitchen", "/documents/d1")]);

    [Fact]
    public void TheTriggerOpensADialogWithAFocusedEmptyInputAndNoResults()
    {
        using BunitContext context = Host(out FakeGlobalSearch search);
        IRenderedComponent<MainLayout> dialog = context.Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));
        Assert.Empty(dialog.FindAll("[data-search-dialog]"));
        Assert.Equal("Search", dialog.Find("[data-search-trigger]").TextContent.Trim());

        dialog.Find("[data-search-trigger]").Click();

        IElement panel = dialog.Find("[data-search-dialog]");
        Assert.Equal("dialog", panel.QuerySelector("[role='dialog']")!.GetAttribute("role"));
        Assert.NotNull(dialog.Find("[data-search-input]"));
        Assert.Empty(dialog.FindAll("[data-search-result]"));
        Assert.Contains(
            context.JSInterop.Invocations,
            invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus");
        Assert.Empty(search.Queries);
    }

    [Fact]
    public void TypingShowsTheMatchesInGroupsWithTheirProjectAndLink()
    {
        using BunitContext context = Host(out FakeGlobalSearch search);
        search.Resolve = _ => Task.FromResult(Everything);
        IRenderedComponent<MainLayout> dialog = Open(context);

        dialog.Find("[data-search-input]").Input("kitchen");

        dialog.WaitForAssertion(() => Assert.Equal(4, dialog.FindAll("[data-search-result]").Count));
        Assert.Equal(["Projects", "Plans", "Documents"], dialog.FindAll("[data-search-group] h3").Select(heading => heading.TextContent.Trim()));
        Assert.Equal(
            ["/projects/p1", "/plans/pl1", "/plans/pl2", "/documents/d1"],
            dialog.FindAll("[data-search-result]").Select(result => result.GetAttribute("href")));
        Assert.Contains("Kitchen plan", dialog.FindAll("[data-search-result]")[1].TextContent, StringComparison.Ordinal);
        Assert.Equal("Kitchen", dialog.FindAll("[data-search-result]")[1].QuerySelector("[data-search-project]")!.TextContent.Trim());
        Assert.Null(dialog.FindAll("[data-search-result]")[0].QuerySelector("[data-search-project]"));
        Assert.Equal(["kitchen"], search.Queries);
    }

    [Fact]
    public void AQueryThatMatchesNothingSaysSoAndAnEmptyQueryShowsAHintOnly()
    {
        using BunitContext context = Host(out _);
        IRenderedComponent<MainLayout> dialog = Open(context);
        Assert.NotNull(dialog.Find("[data-search-hint]"));

        dialog.Find("[data-search-input]").Input("zzz");

        dialog.WaitForAssertion(() => Assert.NotNull(dialog.Find("[data-search-none]")));
        Assert.Empty(dialog.FindAll("[data-search-result]"));
    }

    [Fact]
    public void ClearingTheQueryRemovesTheResults()
    {
        using BunitContext context = Host(out FakeGlobalSearch search);
        search.Resolve = _ => Task.FromResult(Everything);
        IRenderedComponent<MainLayout> dialog = Open(context);
        dialog.Find("[data-search-input]").Input("kitchen");
        dialog.WaitForAssertion(() => Assert.Equal(4, dialog.FindAll("[data-search-result]").Count));

        dialog.Find("[data-search-input]").Input("");

        dialog.WaitForAssertion(() => Assert.Empty(dialog.FindAll("[data-search-result]")));
        Assert.NotNull(dialog.Find("[data-search-hint]"));
    }

    [Fact]
    public async Task ArrowKeysMoveTheActiveResultAndEnterOpensIt()
    {
        using BunitContext context = Host(out FakeGlobalSearch search);
        search.Resolve = _ => Task.FromResult(Everything);
        IRenderedComponent<MainLayout> dialog = Open(context);
        dialog.Find("[data-search-input]").Input("kitchen");
        dialog.WaitForAssertion(() => Assert.Equal(4, dialog.FindAll("[data-search-result]").Count));
        Assert.Equal(0, ActiveIndex(dialog));

        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowDown");
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowDown");
        Assert.Equal(2, ActiveIndex(dialog));
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowUp");
        Assert.Equal(1, ActiveIndex(dialog));
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowDown");
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowDown");
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowDown");
        Assert.Equal(0, ActiveIndex(dialog));
        await dialog.Find("[data-search-input]").KeyDownAsync("ArrowUp");
        Assert.Equal(3, ActiveIndex(dialog));
        Assert.Equal(
            dialog.Find("[data-search-result][data-active]").Id,
            dialog.Find("[data-search-input]").GetAttribute("aria-activedescendant"));

        await dialog.Find("[data-search-input]").KeyDownAsync("Enter");

        Assert.EndsWith("/documents/d1", context.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
        Assert.Empty(dialog.FindAll("[data-search-dialog]"));
    }

    [Fact]
    public async Task EnterWithoutResultsDoesNothing()
    {
        using BunitContext context = Host(out _);
        IRenderedComponent<MainLayout> dialog = Open(context);
        string before = context.Services.GetRequiredService<NavigationManager>().Uri;

        await dialog.Find("[data-search-input]").KeyDownAsync("Enter");

        Assert.Equal(before, context.Services.GetRequiredService<NavigationManager>().Uri);
        Assert.NotNull(dialog.Find("[data-search-dialog]"));
    }

    [Fact]
    public async Task EscapeAndTheBackdropCloseTheDialog()
    {
        using BunitContext context = Host(out _);
        IRenderedComponent<MainLayout> dialog = Open(context);

        await dialog.Find("[data-search-input]").KeyDownAsync("Escape");
        Assert.Empty(dialog.FindAll("[data-search-dialog]"));

        dialog.Find("[data-search-trigger]").Click();
        dialog.Find("[data-backdrop]").Click();
        Assert.Empty(dialog.FindAll("[data-search-dialog]"));
    }

    [Fact]
    public void OnlyTheNewestQueryReplacesTheResults()
    {
        using BunitContext context = Host(out FakeGlobalSearch search);
        TaskCompletionSource<SearchResults> slow = new();
        search.Resolve = query => query == "k" ? slow.Task : Task.FromResult(Everything);
        IRenderedComponent<MainLayout> dialog = Open(context);

        dialog.Find("[data-search-input]").Input("k");
        dialog.Find("[data-search-input]").Input("kitchen");
        dialog.WaitForAssertion(() => Assert.Equal(4, dialog.FindAll("[data-search-result]").Count));
        slow.SetResult(new SearchResults([new("old", "Stale", null, "/projects/old")], [], []));

        dialog.WaitForAssertion(() => Assert.Equal(4, dialog.FindAll("[data-search-result]").Count));
        Assert.DoesNotContain(dialog.FindAll("[data-search-result]"), result => result.TextContent.Contains("Stale", StringComparison.Ordinal));
    }

    private static int ActiveIndex(IRenderedComponent<MainLayout> dialog) =>
        dialog.FindAll("[data-search-result]").ToList().FindIndex(result => result.HasAttribute("data-active"));

    private static IRenderedComponent<MainLayout> Open(BunitContext context)
    {
        IRenderedComponent<MainLayout> dialog = context.Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, (RenderFragment)(_ => { })));
        dialog.Find("[data-search-trigger]").Click();
        return dialog;
    }

    private static BunitContext Host(out FakeGlobalSearch search)
    {
        BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        search = new FakeGlobalSearch();
        context.Services.AddSingleton<IGlobalSearch>(search);
        context.Services.AddSingleton<IToast>(new ToastHub(TimeSpan.FromHours(1)));
        return context;
    }
}