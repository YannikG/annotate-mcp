using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class PlanReviewTests(AnnotateSite site)
{
    private const string Plan = """
        # Rollout

        Keep the first paragraph short.

        Ship the second paragraph after review.

        - Watch the error rate.
        """;

    // A 1x1 PNG, so the browser has a real picture to decode.
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=";

    [Fact]
    public async Task TripleClickingAParagraphOffersTheWholeParagraph()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync(Plan);
        IPage page = await site.OpenAsync(plan.ReviewPath);

        await page.GetByText("Ship the second paragraph after review.").ClickAsync(new LocatorClickOptions { ClickCount = 3 });

        await Expect(page.Locator("[data-annotate-toolbar]")).ToBeVisibleAsync();
        await page.Locator("[data-annotate='c']").ClickAsync();
        await Expect(page.Locator("[data-note-quote]")).ToHaveTextAsync("Ship the second paragraph after review.");
    }

    [Fact]
    public async Task ACommentReachesTheAgentWhenChangesAreRequested()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync(Plan);
        IPage page = await site.OpenAsync(plan.ReviewPath);

        await page.GetByText("Keep the first paragraph short.").ClickAsync(new LocatorClickOptions { ClickCount = 3 });
        await Expect(page.Locator("[data-annotate-toolbar]")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("c");
        await page.Locator("[data-note]").FillAsync("Name the rollback owner.");
        await page.Locator("[data-save-note]").ClickAsync();
        await Expect(page.Locator("[data-annotations]")).ToContainTextAsync("Name the rollback owner.");
        await page.Locator("[data-request-changes]").ClickAsync();
        await Expect(page.Locator("[data-status]")).ToHaveTextAsync("Changes requested");

        string result = await site.Mcp.AwaitPlanReviewAsync(plan.ReviewId);
        Assert.Contains("plan_status=rejected", result, StringComparison.Ordinal);
        Assert.Contains("Name the rollback owner.", result, StringComparison.Ordinal);
        Assert.Contains("Keep the first paragraph short.", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ApprovingWithoutAnnotationsApprovesThePlan()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync(Plan);
        IPage page = await site.OpenAsync(plan.ReviewPath);

        await page.Locator("[data-approve]").ClickAsync();
        await Expect(page.Locator("[data-status]")).ToHaveTextAsync("Approved");

        string result = await site.Mcp.AwaitPlanReviewAsync(plan.ReviewId);
        Assert.Contains("plan_status=approved", result, StringComparison.Ordinal);
        Assert.Contains("Plan ID: " + plan.OwnerId, result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AStoredImageRendersAndEnlarges()
    {
        Submitted first = await site.Mcp.SubmitPlanAsync("# Picture\n\nFirst draft.\n");
        string reference = await site.Mcp.AddImageAsync(first.OwnerId, Png);
        Submitted second = await site.Mcp.SubmitPlanAsync(
            $"# Picture\n\n![Rollout diagram]({reference})\n",
            previousReviewId: first.ReviewId);
        IPage page = await site.OpenAsync(second.ReviewPath);

        ILocator picture = page.Locator("[data-image-picture]");
        await Expect(picture).ToBeVisibleAsync();
        await Expect(picture).ToHaveJSPropertyAsync("naturalWidth", 1);
        ILocator enlarge = page.Locator("[data-image-enlarge]");
        await enlarge.ClickAsync();

        ILocator viewer = page.Locator("[data-image-viewer]");
        await Expect(viewer).ToBeVisibleAsync();
        await Expect(viewer.Locator("[data-image-picture]")).ToHaveAttributeAsync("alt", "Rollout diagram");
        await page.Keyboard.PressAsync("Escape");
        await Expect(viewer).ToBeHiddenAsync();
        await Expect(page.Locator("[data-image] [data-image-picture]")).ToBeVisibleAsync();
        await Expect(enlarge).ToBeFocusedAsync();
        await Expect(page).ToHaveURLAsync(new Regex(Regex.Escape(second.ReviewPath) + "$"));
    }
}