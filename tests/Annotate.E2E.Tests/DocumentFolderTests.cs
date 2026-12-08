using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class DocumentFolderTests(AnnotateSite site)
{
    [Fact]
    public async Task ADocumentMovedIntoAFolderIsFoundThroughItsBreadcrumbAndTheTrail()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync("# Filing guide\n\nKeep this with the audits.\n", "Filing guide");
        IPage documentPage = await site.OpenAsync("/documents/" + document.OwnerId);
        string project = (await documentPage.Locator("[data-page-header] .breadcrumb a").Nth(1).GetAttributeAsync("href"))!;

        IPage library = await site.OpenAsync(project + "/documents");
        await CreateFolderAsync(library, "Audits");
        await OpenFolderAsync(library, "Audits");
        await CreateFolderAsync(library, "2026");

        await documentPage.Locator("[data-page-header] [data-overflow-trigger]").ClickAsync();
        await documentPage.Locator("[data-move-document]").ClickAsync();
        await documentPage.Locator("[data-folder-target] [data-select-trigger]").ClickAsync();
        await documentPage.GetByRole(AriaRole.Option, new() { Name = "Documents / Audits / 2026", Exact = true }).ClickAsync();
        await documentPage.Locator("[data-folder-picker] [data-confirm]").ClickAsync();
        await Expect(documentPage.Locator("[data-toast]")).ToHaveTextAsync("Moved to Documents / Audits / 2026.");
        await Expect(documentPage.Locator("[data-page-header] .breadcrumb")).ToHaveTextAsync(new Regex(@"Documents\s*/\s*Audits\s*/\s*2026"));
        await documentPage.Locator("[data-page-header] [data-breadcrumb-folder]", new() { HasText = "2026" }).ClickAsync();
        await Expect(documentPage.Locator("[data-folder-trail] [aria-current='location']")).ToHaveTextAsync("2026");
        await Expect(documentPage.Locator("[data-document-card]", new() { HasText = "Filing guide" })).ToBeVisibleAsync();

        await OpenFolderAsync(library, "2026");
        ILocator filed = library.Locator("[data-document-card]", new() { HasText = "Filing guide" });
        await Expect(filed).ToBeVisibleAsync();
        await Expect(library.Locator("[data-folder-trail]")).ToHaveTextAsync(new Regex(@"Documents\s*/\s*Audits\s*/\s*2026"));

        await library.Locator("[data-folder-trail] a", new() { HasText = "Audits" }).ClickAsync();
        await Expect(library.Locator("[data-folder-trail] [aria-current='location']")).ToHaveTextAsync("Audits");
        await Expect(library.Locator("[data-folder-card]", new() { HasText = "2026" })).ToBeVisibleAsync();
        await Expect(filed).ToHaveCountAsync(0);

        await library.GoBackAsync();
        await Expect(filed).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TheFolderListInTheMoveDialogIsNotClippedByTheDialog()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync("# Intake notes\n\nFile me somewhere.\n", "Intake notes");
        IPage documentPage = await site.OpenAsync("/documents/" + document.OwnerId);
        string project = (await documentPage.Locator("[data-page-header] .breadcrumb a").Nth(1).GetAttributeAsync("href"))!;

        IPage library = await site.OpenAsync(project + "/documents");
        await CreateFolderAsync(library, "Intake");
        await CreateFolderAsync(library, "Fixtures");
        await CreateFolderAsync(library, "Outbox");

        await documentPage.Locator("[data-page-header] [data-overflow-trigger]").ClickAsync();
        await documentPage.Locator("[data-move-document]").ClickAsync();
        await documentPage.Locator("[data-folder-target] [data-select-trigger]").ClickAsync();
        await Expect(documentPage.GetByRole(AriaRole.Option, new() { Name = "Documents / Outbox", Exact = true })).ToBeVisibleAsync();

        // Every option the list shows must be the topmost element at its centre, without scrolling the dialog.
        bool reachable = await documentPage.Locator("[data-folder-picker] [role='listbox']").EvaluateAsync<bool>("""
            list => {
                const dialog = list.closest('[data-dialog]');
                const box = list.getBoundingClientRect();
                return dialog.scrollTop === 0 && [...list.querySelectorAll('[role="option"]')].every(option => {
                    const r = option.getBoundingClientRect();
                    const y = r.top + r.height / 2;
                    return y > box.bottom || option.contains(document.elementFromPoint(r.left + r.width / 2, y));
                });
            }
            """);
        Assert.True(reachable);
    }

    [Fact]
    public async Task ADocumentIsMovedAndArchivedFromItsCardInTheList()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync("# Card actions\n\nHandled from the list.\n", "Card actions");
        IPage documentPage = await site.OpenAsync("/documents/" + document.OwnerId);
        string project = (await documentPage.Locator("[data-page-header] .breadcrumb a").Nth(1).GetAttributeAsync("href"))!;

        IPage library = await site.OpenAsync(project + "/documents");
        await CreateFolderAsync(library, "Handled");
        ILocator card = library.Locator("[data-document-card]", new() { HasText = "Card actions" });

        await card.Locator("[data-overflow-trigger]").ClickAsync();
        await card.Locator("[data-move-document]").ClickAsync();
        await library.Locator("[data-folder-target] [data-select-trigger]").ClickAsync();
        await library.GetByRole(AriaRole.Option, new() { Name = "Documents / Handled", Exact = true }).ClickAsync();
        await library.Locator("[data-folder-picker] [data-confirm]").ClickAsync();
        await Expect(library.Locator("[data-toast]")).ToHaveTextAsync("Moved to Documents / Handled.");
        await Expect(card).ToHaveCountAsync(0);

        await OpenFolderAsync(library, "Handled");
        await card.Locator("[data-overflow-trigger]").ClickAsync();
        await card.Locator("[data-archive-document]").ClickAsync();
        await library.Locator("[data-dialog] [data-confirm]").ClickAsync();
        await Expect(card).ToHaveCountAsync(0);

        await library.Locator("[data-filter='archived']").ClickAsync();
        await Expect(card).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ACardDraggedOntoAFolderOrATrailStepMovesThere()
    {
        Submitted document = await site.Mcp.SubmitDocumentAsync("# Dragged notes\n\nDrop me in a folder.\n", "Dragged notes");
        IPage documentPage = await site.OpenAsync("/documents/" + document.OwnerId);
        string project = (await documentPage.Locator("[data-page-header] .breadcrumb a").Nth(1).GetAttributeAsync("href"))!;

        IPage library = await site.OpenAsync(project + "/documents");
        await CreateFolderAsync(library, "Dropbox");
        ILocator card = library.Locator("[data-document-card]", new() { HasText = "Dragged notes" });
        ILocator folder = library.Locator("[data-folder-card]", new() { HasText = "Dropbox" });

        await DragAsync(library, card, folder);
        await Expect(library.Locator("[data-toast]")).ToHaveTextAsync("Moved to Documents / Dropbox.");
        await Expect(card).ToHaveCountAsync(0);
        await Expect(library).ToHaveURLAsync(new Regex(@"/documents$"));

        await OpenFolderAsync(library, "Dropbox");
        await DragAsync(library, card, library.Locator("[data-folder-trail] a", new() { HasText = "Documents" }));
        await Expect(card).ToHaveCountAsync(0);
        await library.Locator("[data-folder-trail] a", new() { HasText = "Documents" }).ClickAsync();
        await Expect(card).ToBeVisibleAsync();
    }

    // A person's drag moves the pointer over the target; one jump fires no dragover, so the drop would not happen.
    private static async Task DragAsync(IPage page, ILocator source, ILocator target)
    {
        await source.HoverAsync();
        await page.Mouse.DownAsync();
        LocatorBoundingBoxResult box = (await target.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2, new() { Steps = 10 });
        await page.Mouse.MoveAsync(box.X + box.Width / 2 + 4, box.Y + box.Height / 2, new() { Steps = 2 });
        await page.Mouse.UpAsync();
    }

    private static async Task CreateFolderAsync(IPage page, string name)
    {
        await page.Locator("[data-new-folder]").ClickAsync();
        await page.Locator("[data-folder-name]").FillAsync(name);
        await page.Locator("[data-folder-name-dialog] [data-confirm]").ClickAsync();
        await Expect(page.Locator("[data-folder-card]", new() { HasText = name })).ToBeVisibleAsync();
    }

    private static async Task OpenFolderAsync(IPage page, string name)
    {
        await page.Locator("[data-folder-card]", new() { HasText = name }).Locator(".card-title").ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex(@"\?folder="));
        await Expect(page.Locator("[data-folder-trail] [aria-current='location']")).ToHaveTextAsync(name);
    }
}