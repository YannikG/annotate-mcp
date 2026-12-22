using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class RevisionChangesTests(AnnotateSite site)
{
    [Fact]
    public async Task ViewChangesMarksTheSectionsAndHighlightsTheChangedWord()
    {
        Submitted first = await site.Mcp.SubmitPlanAsync(
            "# Storage\n\nKeep one SQLite file.\n\n# Rollout\n\nShip on Monday.\n");
        Submitted second = await site.Mcp.SubmitPlanAsync(
            "# Storage\n\nKeep one SQLite file.\n\n# Rollout\n\nShip on Friday.\n\n# Monitoring\n\nWatch the error rate.\n",
            previousReviewId: first.ReviewId);
        IPage page = await site.OpenAsync("/plans/" + second.OwnerId);

        ILocator changes = page.Locator("[data-meta] [data-view-changes]");
        await Expect(changes).ToHaveTextAsync("Changes since v1");
        await changes.ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex(Regex.Escape("/plans/" + second.OwnerId + "/changes?to=2") + "$"));
        ILocator files = page.Locator("[data-section-tree] [data-section]");
        await Expect(files.Locator(".changes-name")).ToHaveTextAsync(["Storage", "Rollout", "Monitoring"]);
        await Expect(page.Locator("[data-section-tree] [data-change='modified'] .changes-name")).ToHaveTextAsync("Rollout");
        await Expect(page.Locator("[data-section-tree] [data-change='added'] .changes-name")).ToHaveTextAsync("Monitoring");
        await Expect(page.Locator("[data-unchanged-group] summary")).ToHaveTextAsync("1 unchanged");
        await Expect(page.Locator("[data-section-diff] h2")).ToHaveTextAsync("Rollout");
        await Expect(page.Locator("[data-side='old'] [data-word]")).ToHaveTextAsync("Monday");
        await Expect(page.Locator("[data-side='new'] [data-word]")).ToHaveTextAsync("Friday");

        await page.Locator("[data-section-tree] [data-change='added']").FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await Expect(page.Locator("[data-section-diff] h2")).ToHaveTextAsync("Monitoring");
        await Expect(page).ToHaveURLAsync(new Regex(Regex.Escape("?from=1&to=2&section=") + "\\d$"));
    }

    [Fact]
    public async Task OneEditToALongDocumentChangesOnlyThatLine()
    {
        string markdown = string.Concat(Enumerable.Range(1, 55).Select(part =>
            $"# Part {part}\n\n" + string.Concat(Enumerable.Range(1, 9).Select(line => $"Line {part}.{line} stays.\n\n"))));
        Assert.True(markdown.Split('\n').Length > 1000);
        Submitted first = await site.Mcp.SubmitDocumentAsync(markdown, "Long audit");

        Submitted second = await site.Mcp.ReviseDocumentAsync(first.ReviewId, "Line 42.5 stays.", "Line 42.5 changed.");

        Assert.Equal(first.OwnerId, second.OwnerId);
        IPage page = await site.OpenAsync("/documents/" + second.OwnerId + "/changes");
        await Expect(page.Locator("[data-section-tree] [data-change='modified'] .changes-name")).ToHaveTextAsync("Part 42");
        await Expect(page.Locator("[data-section-tree] [data-change='added'], [data-section-tree] [data-change='deleted']")).ToHaveCountAsync(0);
        await Expect(page.Locator("[data-section-diff] h2")).ToHaveTextAsync("Part 42");
        await Expect(page.Locator("[data-side='old'] [data-word]")).ToHaveTextAsync("stays");
        await Expect(page.Locator("[data-side='new'] [data-word]")).ToHaveTextAsync("changed");
    }
}