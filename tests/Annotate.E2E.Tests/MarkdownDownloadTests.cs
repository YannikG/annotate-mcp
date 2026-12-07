using System.Text;

using Microsoft.Playwright;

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

        await page.Locator("[data-page-actions] [data-overflow-trigger]").ClickAsync();
        IDownload download = await page.RunAndWaitForDownloadAsync(
            () => page.Locator("[data-download-markdown]").ClickAsync());

        Assert.Equal("plan.md", download.SuggestedFilename);
        Assert.Equal(Encoding.UTF8.GetBytes(Plan), await File.ReadAllBytesAsync(await download.PathAsync()));
    }
}