using Annotate.Plans.Application;
using Annotate.Web;
using Annotate.Web.Components.Pages;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class ProjectDocumentFilterTests
{
    [Fact]
    public void CardsShowDocumentStatesAndNoRevisionStatus()
    {
        FakeProjectDocumentPages pages = new()
        {
            Resolve = (_, _) => new ProjectDocumentListing(3, 0,
            [
                Row("doc-open", "Open", reviewOpen: true),
                Row("doc-frozen", "Frozen", readOnly: true),
                Row("doc-quiet", "Quiet"),
            ]),
        };
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), documentPages: pages);
        IRenderedComponent<ProjectDocumentsPage> page = context.Render<ProjectDocumentsPage>(parameters =>
            parameters.Add(component => component.Id, "project-1"));

        page.WaitForAssertion(() => Assert.Equal(3, page.FindAll("[data-document-card]").Count));
        Assert.Equal(
            [["Review open"], ["Read-only"], []],
            page.FindAll("[data-document-card]").Select(card =>
                card.QuerySelectorAll(".card-heading > .card-badges > .badge").Select(badge => badge.TextContent.Trim()).ToArray()));
        Assert.Equal(2, page.FindAll(".card-heading > *").Count(node => node.ClassList.Contains("card-badges")));
        Assert.Equal("pending", page.Find("[data-document-card] [data-document-state='review-open']").GetAttribute("data-state"));
        Assert.DoesNotContain("Changes requested", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("[data-page-next]"));
    }

    [Fact]
    public async Task StatusChipsCountAndFilterDocuments()
    {
        FakeProjectDocumentPages pages = new()
        {
            Resolve = (tab, _) => new ProjectDocumentListing(3, 1,
                tab == ProjectDocumentTab.ReadOnly ? [Row("doc-frozen", "Frozen", readOnly: true)] : [Row("doc-open", "Open", reviewOpen: true)],
                ReviewOpen: 1, ReadOnly: 0),
        };
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), documentPages: pages);
        IRenderedComponent<ProjectDocumentsPage> page = context.Render<ProjectDocumentsPage>(parameters =>
            parameters.Add(component => component.Id, "project-1"));

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-status-filter]")));
        Assert.Empty(page.FindAll("[role='tab'], [role='tablist']"));
        Assert.Equal(["All", "Review open", "Read-only", "Archived"],
            page.FindAll("[data-status-filter] .filter-label").Select(node => node.TextContent));
        Assert.Equal(["3", "1", "0", "1"], page.FindAll("[data-status-filter] .filter-count").Select(node => node.TextContent));
        Assert.Equal("true", page.Find("[data-filter='all']").GetAttribute("aria-pressed"));

        await page.Find("[data-filter='read-only']").ClickAsync();

        page.WaitForAssertion(() => Assert.Equal("Frozen", page.Find("[data-document-card] .card-title").TextContent));
        Assert.Equal((ProjectDocumentTab.ReadOnly, 1), (pages.Calls[^1].Tab, pages.Calls[^1].Page));
        Assert.Equal("true", page.Find("[data-filter='read-only']").GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task NextPageAsksForThatPageAndAChipStartsOnPageOne()
    {
        FakeProjectDocumentPages pages = new()
        {
            Resolve = (tab, page) =>
            {
                if (tab == ProjectDocumentTab.Archived)
                {
                    return new ProjectDocumentListing(21, 1, [Row("doc-kept", "Kept", archived: true)]);
                }

                ProjectDocumentRow[] rows = page < 2
                    ? Enumerable.Range(1, 20).Select(index => Row("doc-" + index, index.ToString("00"))).ToArray()
                    : [Row("doc-0", "00")];
                return new ProjectDocumentListing(21, 1, rows);
            },
        };
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), documentPages: pages);
        IRenderedComponent<ProjectDocumentsPage> page = context.Render<ProjectDocumentsPage>(parameters =>
            parameters.Add(component => component.Id, "project-1"));

        page.WaitForAssertion(() => Assert.Equal(20, page.FindAll("[data-document-card]").Count));
        Assert.Equal("Page 1 of 2", page.Find("[data-page-status]").TextContent);
        Assert.True(page.Find("[data-page-prev]").HasAttribute("disabled"));
        await page.Find("[data-page-next]").ClickAsync();
        page.WaitForAssertion(() =>
        {
            Assert.Equal("00", page.Find("[data-document-card] .card-title").TextContent);
            Assert.Single(page.FindAll("[data-document-card]"));
            Assert.Equal("Page 2 of 2", page.Find("[data-page-status]").TextContent);
        });
        Assert.Equal((ProjectDocumentTab.Active, 2), (pages.Calls[^1].Tab, pages.Calls[^1].Page));

        await page.Find("[data-filter='archived']").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("Kept", page.Find("[data-document-card] .card-title").TextContent));
        Assert.Equal((ProjectDocumentTab.Archived, 1), (pages.Calls[^1].Tab, pages.Calls[^1].Page));
        Assert.Equal("Archived", page.Find("[data-document-card] [data-document-state='archived']").TextContent.Trim());
        Assert.Empty(page.FindAll("[data-page-next]"));
    }

    private static FakePlans Project()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 1));
        return plans;
    }

    private static ProjectDocumentRow Row(
        string documentId,
        string title,
        bool readOnly = false,
        bool reviewOpen = false,
        bool archived = false) =>
        new(documentId, title, 1, DateTimeOffset.UnixEpoch, readOnly, reviewOpen, archived);
}