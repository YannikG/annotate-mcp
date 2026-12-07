using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class DocumentReviewTests(AnnotateSite site)
{
    private const string Document = """
        # Guide

        ## Settled

        This text is agreed and stays.

        ## Open

        This part can still change.
        """;

    [Fact]
    public async Task LockingASectionTintsItAndRefusesSelections()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync(Document, "Lock guide");
        IPage page = await site.OpenAsync(document.ReviewPath);

        ILocator heading = page.Locator("h2", new PageLocatorOptions { HasText = "Settled" });
        await heading.HoverAsync();
        await heading.Locator("[data-lock-block]").ClickAsync();

        ILocator section = page.Locator("[data-locked-section]");
        await Expect(section).ToContainTextAsync("This text is agreed and stays.");
        await Expect(section).Not.ToContainTextAsync("This part can still change.");
        await Expect(heading.Locator("[data-lock-chip]")).ToHaveTextAsync("Locked");

        await page.GetByText("This text is agreed and stays.").ClickAsync(new LocatorClickOptions { ClickCount = 3 });
        await Expect(page.Locator("[data-toast]")).ToHaveTextAsync("This block is locked.");
        await Expect(page.Locator("[data-annotate-toolbar]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TheOverflowMenuWorksFromTheKeyboardAndMakesTheDocumentReadOnly()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync(Document, "Menu guide");
        IPage page = await site.OpenAsync("/documents/" + document.OwnerId);

        ILocator trigger = page.Locator("[data-overflow-trigger]");
        ILocator menu = page.GetByRole(AriaRole.Menu);
        await trigger.FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(menu).ToBeVisibleAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(page.Locator("[data-download-report]")).ToHaveAttributeAsync("data-active", "true");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(page.Locator("[data-download-markdown]")).ToHaveAttributeAsync("data-active", "true");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(page.Locator("[data-read-only-document]")).ToHaveAttributeAsync("data-active", "true");
        await page.Keyboard.PressAsync("Enter");

        await Expect(page.Locator("[data-document-state='read-only']")).ToHaveTextAsync("Read-only");
        await Expect(menu).ToBeHiddenAsync();
    }

    [Fact]
    public async Task AcceptingADocumentReviewClosesIt()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync(Document, "Accept guide");
        IPage page = await site.OpenAsync("/documents/" + document.OwnerId);
        await Expect(page.Locator("[data-document-state='review-open']")).ToHaveTextAsync("Review open");

        await page.Locator("[data-continue-review]").ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex(Regex.Escape(document.ReviewPath) + "$"));
        await page.Locator("[data-accept]").ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex("/documents/" + Regex.Escape(document.OwnerId) + "$"));
        await Expect(page.Locator("[data-document-state='review-open']")).ToHaveCountAsync(0);
        await page.Locator("[data-page-actions] [data-overflow-trigger]").ClickAsync();
        await Expect(page.Locator("[data-download-report]")).ToBeVisibleAsync();

        string result = await site.Mcp.AwaitDocumentReviewAsync(document.ReviewId);
        Assert.Contains("Document review status: accepted.", result, StringComparison.Ordinal);
    }
}