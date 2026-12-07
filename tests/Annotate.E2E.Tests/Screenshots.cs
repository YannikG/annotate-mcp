using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

// Captures the documentation screenshots into the folder named by ANNOTATE_SCREENSHOTS.
// build/screenshots.sh runs it; build/e2e.sh and CI leave the Screenshots category out.
[Trait("Category", "Screenshots")]
public sealed class Screenshots(AnnotateSite site) : IClassFixture<AnnotateSite>
{
    private const int Width = 1440;

    private readonly string? output = Environment.GetEnvironmentVariable("ANNOTATE_SCREENSHOTS");

    [Fact]
    public async Task CaptureTheDocumentationScreenshots()
    {
        if (string.IsNullOrEmpty(output))
        {
            return;
        }

        Directory.CreateDirectory(output);
        Mcp shop = site.McpFor(ScreenshotDemo.ShopFolder, "Claude Code", "claude-sonnet-4-5");
        Mcp api = site.McpFor(ScreenshotDemo.ApiFolder, "Cursor", "gpt-5");
        IPage blank = await site.OpenBlankAsync(Width);

        // Plans in every state, so the filter chips and the dashboard have something to show.
        Submitted coupons = await shop.SubmitPlanAsync(ScreenshotDemo.Coupons);
        await ApproveAsync(coupons);
        await shop.CallAsync("archive_plan", new Dictionary<string, object?> { ["planId"] = coupons.OwnerId });
        await ApproveAsync(await shop.SubmitPlanAsync(ScreenshotDemo.Search));
        await ApproveAsync(await api.SubmitPlanAsync(ScreenshotDemo.ApiVersioning));
        await RequestChangesAsync(await shop.SubmitPlanAsync(ScreenshotDemo.Emails), "Retry three times with backoff", "Say how long a parked message is kept.");
        await shop.SubmitPlanAsync(ScreenshotDemo.RateLimit);

        Submitted wishlistV1 = await shop.SubmitPlanAsync(ScreenshotDemo.WishlistV1, summary: ScreenshotDemo.Wishlist);
        await RequestChangesAsync(wishlistV1, "Signed-in customers can save", "What happens for guests who are not signed in?");
        await blank.SetContentAsync(ScreenshotDemo.Wireframe);
        byte[] wireframe = await blank.Locator("#card").ScreenshotAsync();
        string image = await shop.AddImageAsync(wishlistV1.OwnerId, Convert.ToBase64String(wireframe));
        Submitted wishlist = await shop.SubmitPlanAsync(ScreenshotDemo.WishlistV2(image), wishlistV1.ReviewId, ScreenshotDemo.Wishlist);

        // Documents at the top of the library and in two folders.
        Submitted checkout = await shop.SubmitDocumentAsync(ScreenshotDemo.Checkout, "Checkout architecture review");
        Submitted release = await shop.SubmitDocumentAsync(ScreenshotDemo.ReleaseChecklist, "Release checklist");
        Submitted onboarding = await shop.SubmitDocumentAsync(ScreenshotDemo.Onboarding, "Onboarding guide for new developers");
        await shop.SubmitDocumentAsync(ScreenshotDemo.DependencyAudit, "Dependency audit", "Audits");
        await shop.SubmitDocumentAsync(ScreenshotDemo.AccessibilityAudit, "Accessibility audit", "Audits");
        await shop.SubmitDocumentAsync(ScreenshotDemo.SearchNotes, "Search index notes", "Architecture notes");
        await MakeReadOnlyAsync(release);
        await AcceptAsync(onboarding);

        IPage review = await OpenAsync(wishlist.ReviewPath);
        await AnnotateAsync(review, "Move to cart, and remove.", "Should Remove ask before it deletes the item?");
        await review.GetByText("Guests keep a wishlist in the browser").ClickAsync(new LocatorClickOptions { ClickCount = 3 });
        await Expect(review.Locator("[data-annotate-toolbar]")).ToBeVisibleAsync();
        await CaptureAsync(blank, review, "review");

        IPage dark = await OpenAsync(wishlist.ReviewPath);
        await dark.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
        await Expect(dark.Locator("html.dark")).ToHaveCountAsync(1);
        await CaptureAsync(blank, dark, "review-dark");

        IPage plan = await OpenAsync("/plans/" + wishlist.OwnerId);
        await DiagramsAsync(plan);
        await CaptureAsync(blank, plan, "plan");
        await plan.Locator("[data-image-enlarge]").ClickAsync();
        await Expect(plan.Locator("[data-image-viewer]")).ToBeVisibleAsync();
        await CaptureAsync(blank, plan, "image-viewer");

        IPage changes = await OpenAsync($"/plans/{wishlist.OwnerId}/changes?from=1&to=2&section=4");
        await Expect(changes.Locator("[data-section-diff]")).ToBeVisibleAsync();
        await CaptureAsync(blank, changes, "compare-revisions");

        IPage locked = await OpenAsync(checkout.ReviewPath);
        ILocator heading = locked.Locator("h2", new PageLocatorOptions { HasText = "Summary" });
        await heading.HoverAsync();
        await heading.Locator("[data-lock-block]").ClickAsync();
        await Expect(heading.Locator("[data-lock-chip]")).ToHaveTextAsync("Locked");
        await DiagramsAsync(locked);
        await CaptureAsync(blank, locked, "document-locked");
        await locked.SetViewportSizeAsync(Width, 2400);
        await CaptureAsync(blank, locked, "references", await ClipAsync(locked, "Latency"));

        string project = await ProjectPathAsync(wishlist.OwnerId);
        IPage plans = await OpenAsync(project);
        await CaptureAsync(blank, plans, "project");
        IPage library = await OpenAsync(project + "/documents");
        await Expect(library.Locator("[data-folder-card]")).ToHaveCountAsync(2);
        await CaptureAsync(blank, library, "documents");

        IPage dashboard = await OpenAsync("/");
        await CaptureAsync(blank, dashboard, "dashboard");
    }

    private Task<IPage> OpenAsync(string path) => site.OpenAsync(path, Width);

    private async Task ApproveAsync(Submitted plan)
    {
        IPage page = await OpenAsync(plan.ReviewPath);
        await page.Locator("[data-approve]").ClickAsync();
        await Expect(page.Locator("[data-status]")).ToHaveTextAsync("Approved");
        await page.Context.CloseAsync();
    }

    private async Task RequestChangesAsync(Submitted plan, string quote, string note)
    {
        IPage page = await OpenAsync(plan.ReviewPath);
        await AnnotateAsync(page, quote, note);
        await page.Locator("[data-request-changes]").ClickAsync();
        await Expect(page.Locator("[data-status]")).ToHaveTextAsync("Changes requested");
        await page.Context.CloseAsync();
    }

    private static async Task AnnotateAsync(IPage page, string quote, string note)
    {
        await page.GetByText(quote).First.ClickAsync(new LocatorClickOptions { ClickCount = 3 });
        await Expect(page.Locator("[data-annotate-toolbar]")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("c");
        await page.Locator("[data-note]").FillAsync(note);
        await page.Locator("[data-save-note]").ClickAsync();
        await Expect(page.Locator("[data-annotations]")).ToContainTextAsync(note);
    }

    private async Task MakeReadOnlyAsync(Submitted document)
    {
        IPage page = await OpenAsync("/documents/" + document.OwnerId);
        await page.Locator("[data-page-header] [data-overflow-trigger]").ClickAsync();
        await page.Locator("[data-read-only-document]").ClickAsync();
        await Expect(page.Locator("[data-document-state='read-only']")).ToHaveTextAsync("Read-only");
        await page.Context.CloseAsync();
    }

    private async Task AcceptAsync(Submitted document)
    {
        IPage page = await OpenAsync(document.ReviewPath);
        await page.Locator("[data-accept]").ClickAsync();
        await Expect(page.Locator("[data-document-state='review-open']")).ToHaveCountAsync(0);
        await page.Context.CloseAsync();
    }

    private async Task<string> ProjectPathAsync(string planId)
    {
        IPage page = await OpenAsync("/plans/" + planId);
        string path = (await page.Locator("[data-page-header] .breadcrumb a").Nth(1).GetAttributeAsync("href"))!;
        await page.Context.CloseAsync();
        return path;
    }

    private static async Task DiagramsAsync(IPage page)
    {
        ILocator diagrams = page.Locator("[data-mermaid-canvas] svg");
        int count = await page.Locator("[data-mermaid]").CountAsync();
        for (int index = 0; index < count; index++)
        {
            await Expect(diagrams.Nth(index)).ToBeAttachedAsync();
        }
    }

    // The part of a tall viewport from a heading to the end of the revision.
    private static async Task<Clip> ClipAsync(IPage page, string heading)
    {
        float[] box = await page.EvaluateAsync<float[]>(
            """
            text => {
                const h = [...document.querySelectorAll("h2")].find(e => e.textContent.includes(text));
                const column = h.closest(".document").getBoundingClientRect();
                const top = h.getBoundingClientRect().top - 24;
                return [column.left - 16, top, column.width + 32, column.bottom + 16 - top];
            }
            """,
            heading);
        return new Clip { X = box[0], Y = box[1], Width = box[2], Height = box[3] };
    }

    // Drops focus and hover, waits for toasts to leave, and writes a WebP that the blank page encodes.
    private async Task CaptureAsync(IPage blank, IPage page, string name, Clip? clip = null)
    {
        await page.EvaluateAsync("() => document.activeElement instanceof HTMLHeadingElement && document.activeElement.blur()");
        await page.Mouse.MoveAsync(Width - 4, 75);
        await Expect(page.Locator("[data-toast]")).ToBeHiddenAsync(new() { Timeout = 10_000 });
        byte[] png = await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Animations = ScreenshotAnimations.Disabled,
            Clip = clip,
        });
        string webp = await blank.EvaluateAsync<string>(
            """
            async png => {
                const bitmap = await createImageBitmap(await (await fetch("data:image/png;base64," + png)).blob());
                const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
                canvas.getContext("2d").drawImage(bitmap, 0, 0);
                const bytes = new Uint8Array(await (await canvas.convertToBlob({ type: "image/webp", quality: 0.9 })).arrayBuffer());
                let text = "";
                for (const byte of bytes) text += String.fromCharCode(byte);
                return btoa(text);
            }
            """,
            Convert.ToBase64String(png));
        await File.WriteAllBytesAsync(Path.Combine(output!, name + ".webp"), Convert.FromBase64String(webp));
    }
}