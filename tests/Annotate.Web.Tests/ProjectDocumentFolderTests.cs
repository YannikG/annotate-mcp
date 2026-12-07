using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Web;
using Annotate.Web.Components.Pages;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using PlanRevisionId = Annotate.Plans.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class ProjectDocumentFolderTests
{
    [Fact]
    public void AFolderShowsItsChildFoldersBeforeItsDocumentsUnderATrail()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, "f-audits");

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("[data-folder-card]").Count));
        Assert.Equal("f-audits", pages.Folders[^1]);
        Assert.Equal(["2026", "Old"], page.FindAll("[data-folder-card] .card-title").Select(node => node.TextContent.Trim()));
        Assert.Equal("/projects/project-1/documents?folder=f-2026", page.Find("[data-folder-card] .card-title").GetAttribute("href"));
        Assert.Equal(
            ["data-folder-card", "data-folder-card", "data-document-card"],
            page.FindAll("[data-document-list] > li").Select(item => item.HasAttribute("data-folder-card") ? "data-folder-card" : "data-document-card"));

        IElement trail = page.Find("[data-folder-trail]");
        Assert.Equal("/projects/project-1/documents", trail.QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("Documents", trail.QuerySelector("a")!.TextContent);
        Assert.Equal("Audits", trail.QuerySelector("[aria-current='location']")!.TextContent);
        Assert.Single(page.FindAll("[data-project-tabs]"));
        Assert.NotNull(page.Find("[data-list-controls] [data-new-folder]"));
    }

    [Fact]
    public async Task TheTitleFilterNarrowsFoldersAndArchivedHidesThem()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, "f-audits");
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("[data-folder-card]").Count));

        await page.Find("[data-title-filter]").InputAsync(new() { Value = "OL" });
        page.WaitForAssertion(() => Assert.Equal(["Old"], page.FindAll("[data-folder-card] .card-title").Select(node => node.TextContent.Trim())));

        await page.Find("[data-filter='archived']").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(ProjectDocumentTab.Archived, pages.Calls[^1].Tab));
        Assert.Empty(page.FindAll("[data-folder-card]"));
        Assert.Empty(page.FindAll("[data-folder-trail]"));
        Assert.Empty(page.FindAll("[data-new-folder]"));
    }

    [Fact]
    public async Task NewFolderGoesIntoTheFolderOnScreenAndShowsIt()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, "f-audits");
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-new-folder]")));
        await page.Find("[data-title-filter]").InputAsync(new() { Value = "zzz" });
        await page.Find("[data-filter='read-only']").ClickAsync();

        await page.Find("[data-new-folder]").ClickAsync();
        Assert.Equal("New folder", page.Find("[data-dialog] h2").TextContent);
        await page.Find("[data-folder-name]").InputAsync(new() { Value = "Reports" });
        await page.Find("[data-folder-name-dialog]").SubmitAsync();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[data-dialog]")));
        Assert.Equal("create f-audits Reports", folders.Calls[^1]);
        page.WaitForAssertion(() => Assert.Contains("Reports", page.FindAll("[data-folder-card] .card-title").Select(node => node.TextContent.Trim())));
        Assert.Equal("true", page.Find("[data-filter='all']").GetAttribute("aria-pressed"));
        Assert.Equal("", page.Find("[data-title-filter]").GetAttribute("value") ?? "");
    }

    [Fact]
    public async Task AnEmptyFolderIsDeletedAtOnceAndAFullOneAsksFirst()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        FakeReviews reviews = new();
        folders.Delete = (id, deletion) => (id.Value, deletion) switch
        {
            ("f-old", FolderDeletion.OnlyIfEmpty) => new FolderChange.NotEmpty(),
            ("f-old", FolderDeletion.DeleteContents) => new FolderChange.Done(["rev-9"]),
            _ => new FolderChange.Done([]),
        };
        using BunitContext context = BrowseHost.Open(plans, reviews, documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, "f-audits");
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("[data-folder-card]").Count));

        await Card(page, "f-2026").QuerySelector("[data-delete-folder]")!.ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("delete f-2026 OnlyIfEmpty { }", folders.Calls[^1]));
        Assert.Empty(page.FindAll("[data-dialog]"));

        await Card(page, "f-old").QuerySelector("[data-delete-folder]")!.ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("Delete “Old”?", page.Find("[data-dialog] h2").TextContent));
        Assert.True(page.Find("[data-move-contents]").HasAttribute("checked"));
        await page.Find("[data-delete-contents]").ClickAsync();
        Assert.Empty(page.FindAll("[data-folder-delete-dialog] [data-folder-target]"));
        await page.Find("[data-folder-delete-dialog]").SubmitAsync();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[data-dialog]")));
        Assert.Equal("delete f-old DeleteContents { }", folders.Calls[^1]);
        Assert.Equal(["rev-9"], reviews.RemovedRevisions);
    }

    [Fact]
    public async Task MovingAFolderOffersEveryPlaceButItselfAndItsChildren()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, null);
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("[data-folder-card]").Count));

        await Card(page, "f-audits").QuerySelector("[data-move-folder]")!.ClickAsync();
        await page.Find("[data-folder-target] [data-select-trigger]").ClickAsync();
        Assert.Equal(
            ["Documents", "Documents / Other"],
            page.FindAll("[data-folder-target] [role='option']").Select(option => option.TextContent.Trim()));
        await page.FindAll("[data-folder-target] [role='option']")[1].ClickAsync();
        await page.Find("[data-folder-picker]").SubmitAsync();

        page.WaitForAssertion(() => Assert.Equal("move f-audits f-other", folders.Calls[^1]));
    }

    [Fact]
    public void AnUnknownFolderIsNotFound()
    {
        (FakePlans plans, FakeFolders folders, FakeProjectDocumentPages pages) = Library();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), documentPages: pages, folders: folders);
        IRenderedComponent<ProjectDocumentsPage> page = RenderAt(context, "missing");

        page.WaitForAssertion(() => Assert.Equal("Not found", page.Find("h1").TextContent));
    }

    [Fact]
    public void TheDocumentPageBreadcrumbShowsTheFolderPath()
    {
        (FakePlans plans, FakeFolders folders, _) = Library();
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = new DocumentDetail(
            new DocumentId("doc-1"), new ProjectId("project-1"), "Audit", null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, DateTimeOffset.UnixEpoch)], false, false, [],
            new FolderId("f-2026"));
        documents.Revisions["rev-1"] = new DocumentRevisionDetail(
            new PlanRevisionId("rev-1"), new DocumentId("doc-1"), 1, "# Audit\n", null, [], null, null, false);
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), folders: folders);
        context.Services.AddSingleton<IDocuments>(documents);
        IRenderedComponent<DocumentPage> page = context.Render<DocumentPage>(parameters => parameters.Add(component => component.Id, "doc-1"));

        page.WaitForAssertion(() => Assert.Equal(
            [
                ("Projects", "/projects"),
                ("Atlas", "/projects/project-1"),
                ("Documents", "/projects/project-1/documents"),
                ("Audits", "/projects/project-1/documents?folder=f-audits"),
                ("2026", "/projects/project-1/documents?folder=f-2026"),
            ],
            page.FindAll("[data-page-header] .breadcrumb a").Select(link => (link.TextContent.Trim(), link.GetAttribute("href")))));
        Assert.Equal("Audit", page.Find("[data-page-header] h1").TextContent);
    }

    [Fact]
    public async Task MoveOnTheDocumentPageFilesTheDocument()
    {
        (FakePlans plans, FakeFolders folders, _) = Library();
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = new DocumentDetail(
            new DocumentId("doc-1"), new ProjectId("project-1"), "Audit", null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, DateTimeOffset.UnixEpoch)], false, false, [],
            new FolderId("f-audits"));
        documents.Revisions["rev-1"] = new DocumentRevisionDetail(
            new PlanRevisionId("rev-1"), new DocumentId("doc-1"), 1, "# Audit\n", null, [], null, null, false);
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews(), folders: folders);
        context.Services.AddSingleton<IDocuments>(documents);
        IRenderedComponent<DocumentPage> page = context.Render<DocumentPage>(parameters => parameters.Add(component => component.Id, "doc-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-move-document]")));

        await page.Find("[data-move-document]").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("Move this document", page.Find("[data-dialog] h2").TextContent));
        Assert.Equal("Documents / Audits", page.Find("[data-folder-target] [data-select-trigger]").TextContent.Trim());
        await page.Find("[data-folder-target] [data-select-trigger]").ClickAsync();
        await page.FindAll("[data-folder-target] [role='option']")[0].ClickAsync();
        await page.Find("[data-folder-picker]").SubmitAsync();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[data-dialog]")));
        Assert.Equal("file doc-1 top", folders.Calls[^1]);
        Assert.Equal("Moved to Documents.", context.Services.GetRequiredService<IToast>().Message);
    }

    private static IRenderedComponent<ProjectDocumentsPage> RenderAt(BunitContext context, string? folder)
    {
        NavigationManager navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(folder is null ? "/projects/project-1/documents" : "/projects/project-1/documents?folder=" + folder);
        return context.Render<ProjectDocumentsPage>(parameters => parameters.Add(component => component.Id, "project-1"));
    }

    private static IElement Card(IRenderedComponent<ProjectDocumentsPage> page, string folder) =>
        page.Find($"[data-folder-card][data-folder-id='{folder}']");

    private static (FakePlans Plans, FakeFolders Folders, FakeProjectDocumentPages Pages) Library()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 1));
        FakeFolders folders = new();
        folders.All.Add(new FolderSummary(new FolderId("f-audits"), null, "Audits"));
        folders.All.Add(new FolderSummary(new FolderId("f-old"), new FolderId("f-audits"), "Old"));
        folders.All.Add(new FolderSummary(new FolderId("f-2026"), new FolderId("f-audits"), "2026"));
        folders.All.Add(new FolderSummary(new FolderId("f-other"), null, "Other"));
        FakeProjectDocumentPages pages = new()
        {
            Resolve = (_, _) => new ProjectDocumentListing(1, 0,
                [new ProjectDocumentRow("doc-1", "Audit", 1, DateTimeOffset.UnixEpoch, false, false, false)]),
        };
        return (plans, folders, pages);
    }
}