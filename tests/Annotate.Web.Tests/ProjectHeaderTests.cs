using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;
using Annotate.Web.Components.Pages;

using Bunit;

namespace Annotate.Web.Tests;

public sealed class ProjectHeaderTests
{
    [Fact]
    public void ProjectHeaderKeepsEditAsAButtonAndMovesArchiveAndDeleteIntoTheOverflow()
    {
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), Plans(), Documents());
        IRenderedComponent<ProjectPage> page = context.Render<ProjectPage>(parameters => parameters.Add(component => component.Id, "project-1"));

        page.WaitForAssertion(() =>
        {
            IElement header = page.Find("[data-page-header]");
            Assert.Equal("Atlas", header.QuerySelector("h1")!.TextContent);
            Assert.Equal("Atlas", header.QuerySelector(".breadcrumb [aria-current='page']")!.TextContent);
            Assert.Equal("/work/atlas", header.QuerySelector("[data-meta]")!.TextContent.Trim());
            IElement actions = header.QuerySelector("[data-page-actions]")!;
            Assert.Equal("Edit", actions.QuerySelector("button[data-edit]:not([role])")!.TextContent.Trim());
            Assert.Equal(
                ["Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneTabRowLinksPlansAndDocumentsWithTheirCounts(bool documentsRoute)
    {
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), Plans(), Documents());
        IRenderedComponent<Microsoft.AspNetCore.Components.IComponent> page = documentsRoute
            ? context.Render<ProjectDocumentsPage>(parameters => parameters.Add(component => component.Id, "project-1"))
            : context.Render<ProjectPage>(parameters => parameters.Add(component => component.Id, "project-1"));

        page.WaitForAssertion(() =>
        {
            IElement[] links = [.. page.FindAll("[data-project-tabs] a")];
            Assert.Equal(["/projects/project-1", "/projects/project-1/documents"], links.Select(link => link.GetAttribute("href")));
            Assert.Equal(["Plans 3", "Documents 2"], links.Select(link => string.Join(' ', link.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));
            Assert.Equal(documentsRoute ? [null, "page"] : ["page", null], links.Select(link => link.GetAttribute("aria-current")));
            Assert.Empty(page.FindAll(".browse-nav"));
        });
    }

    [Fact]
    public async Task TitleFilterAsksForTheFirstPageOfMatchingPlans()
    {
        FakeProjectPlanPages plans = Plans();
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), plans, Documents());
        IRenderedComponent<ProjectPage> page = context.Render<ProjectPage>(parameters => parameters.Add(component => component.Id, "project-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-title-filter]")));

        await page.Find("[data-title-filter]").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "stor" });

        page.WaitForAssertion(() => Assert.Equal("stor", plans.Titles[^1]));
        Assert.Equal((ProjectPlanTab.Pending, 1), (plans.Calls[^1].Tab, plans.Calls[^1].Page));
        Assert.Equal("stor", page.Find("[data-title-filter]").GetAttribute("value"));
    }

    [Fact]
    public async Task TitleFilterAsksForMatchingDocumentsAndSaysWhenNoneMatch()
    {
        FakeProjectDocumentPages documents = new() { Resolve = (_, _) => ProjectDocumentListing.Empty };
        using BunitContext context = BrowseHost.Open(Project(), new FakeReviews(), Plans(), documents);
        IRenderedComponent<ProjectDocumentsPage> page = context.Render<ProjectDocumentsPage>(parameters => parameters.Add(component => component.Id, "project-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-title-filter]")));

        await page.Find("[data-title-filter]").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "audit" });

        page.WaitForAssertion(() => Assert.Equal("audit", documents.Titles[^1]));
        Assert.Equal("No documents match this filter.", page.Find(".empty-state h2").TextContent);
    }

    private static FakePlans Project()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 3));
        return plans;
    }

    private static FakeProjectPlanPages Plans() => new()
    {
        Listing = new ProjectPlanListing(3, 1, 1, 1, 0,
            [new ProjectPlanRow("plan-1", "Storage", 1, DateTimeOffset.UnixEpoch, "review-1", ReviewStatus.Pending)]),
    };

    private static FakeProjectDocumentPages Documents() => new()
    {
        Resolve = (_, _) => new ProjectDocumentListing(2, 0, []),
    };
}