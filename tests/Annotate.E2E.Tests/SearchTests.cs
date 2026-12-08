using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class SearchTests(AnnotateSite site)
{
    [Fact]
    public async Task AFuzzyQueryFindsADocumentFromAnyPageAndEnterOpensIt()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync("# Ledger\n\nNumbers.\n", "Zephyr ledger audit");
        IPage page = await site.OpenAsync("/projects");

        await page.Keyboard.PressAsync("ControlOrMeta+k");
        ILocator input = page.Locator("[data-search-input]");
        await Expect(input).ToBeFocusedAsync();
        await Expect(page.Locator("[data-search-result]")).ToHaveCountAsync(0);
        await page.Keyboard.TypeAsync("zphrldg");

        ILocator result = page.Locator("[data-search-result]", new() { HasText = "Zephyr ledger audit" });
        await Expect(result).ToBeVisibleAsync();
        await Expect(result.Locator("[data-search-project]")).Not.ToBeEmptyAsync();
        await page.Keyboard.PressAsync("Enter");

        await Expect(page).ToHaveURLAsync(new Regex("/documents/" + Regex.Escape(document.OwnerId) + "$"));
        await Expect(page.Locator("[data-search-dialog]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheSearchButtonOpensTheDialogAndEscapeClosesIt()
    {
        IPage page = await site.OpenAsync("/projects");

        await page.Locator("[data-search-trigger]").ClickAsync();
        await Expect(page.Locator("[data-search-input]")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");

        await Expect(page.Locator("[data-search-dialog]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TypingAnnotationShortcutLettersIntoTheSearchFieldOnAReviewPageOnlyTypes()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync("# Rollout\n\nKeep the first paragraph short.\n");
        IPage page = await site.OpenAsync(plan.ReviewPath);
        await page.GetByText("Keep the first paragraph short.").ClickAsync(new LocatorClickOptions { ClickCount = 3 });
        await Expect(page.Locator("[data-annotate-toolbar]")).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("ControlOrMeta+k");
        await Expect(page.Locator("[data-search-input]")).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("drsc");

        await Expect(page.Locator("[data-search-input]")).ToHaveValueAsync("drsc");
        await Expect(page.Locator("[data-note-dialog]")).ToHaveCountAsync(0);
        await Expect(page.Locator("[data-annotations] > *")).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.Locator("[data-annotations] > *")).ToHaveCountAsync(0);
    }
}