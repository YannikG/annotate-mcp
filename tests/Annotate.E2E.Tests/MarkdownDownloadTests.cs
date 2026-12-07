using System.Text;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class MarkdownDownloadTests(AnnotateSite site)
{
    private const string Plan = "# Rollout\n\nShip the change – then watch the error rate.\n\n- Größe stays the same.\n";

    [Fact]
    public async Task DownloadMarkdownSavesThePendingPlanAsSubmitted()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync(Plan);
        IPage page = await site.OpenAsync("/plans/" + plan.OwnerId);
        await page.SetViewportSizeAsync(1280, 900);

        ILocator annotations = page.Locator("[data-page-actions] [data-panel-trigger='annotations']");
        ILocator column = page.Locator("[data-side-panel='annotations']");
        await Expect(annotations).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(column).ToBeHiddenAsync();
        await annotations.ClickAsync();
        await Expect(annotations).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(column).ToBeVisibleAsync();

        await page.Locator("[data-page-actions] [data-overflow-trigger]").ClickAsync();
        IDownload download = await page.RunAndWaitForDownloadAsync(
            () => page.Locator("[data-download-markdown]").ClickAsync());

        Assert.Equal("plan.md", download.SuggestedFilename);
        Assert.Equal(Encoding.UTF8.GetBytes(Plan), await File.ReadAllBytesAsync(await download.PathAsync()));
    }
}