using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web.Components.Pages;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using RevisionId = Annotate.Plans.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class ChangesPageTests
{
    private const string Older =
        "# Alpha\n\nalpha one\n\n# Beta\n\nbeta\n\n# Gamma\n\ngamma\n\n# Delta\n\ndelta\n";

    private const string Newer =
        "# Alpha\n\nalpha two\n\n# Beta\n\nbeta\n\n# Gamma\n\ngamma\n\n# Epsilon\n\nnew\n";

    [Fact]
    public void TheTreeMarksEachSectionAndCollapsesUnchangedOnes()
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanChangesPage> page = RenderAt(context, "/plans/plan-1/changes");

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-section-tree]")));
        IReadOnlyList<IElement> files = page.FindAll("[data-section-tree] [data-section]");
        Assert.Equal(
            ["Alpha", "Beta", "Gamma", "Delta", "Epsilon"],
            files.Select(file => file.QuerySelector(".changes-name")!.TextContent));
        Assert.Equal(
            ["modified", "unchanged", "unchanged", "deleted", "added"],
            files.Select(file => file.GetAttribute("data-change")));
        Assert.Equal("+1", files[0].QuerySelector("[data-added]")!.TextContent);
        Assert.Equal("−1", files[0].QuerySelector("[data-removed]")!.TextContent);
        Assert.Equal("/plans/plan-1/changes?from=1&to=2&section=4", files[3].GetAttribute("href"));

        IElement group = page.Find("[data-unchanged-group]");
        Assert.Equal("2 unchanged", group.QuerySelector("summary")!.TextContent.Trim());
        Assert.Equal(["Beta", "Gamma"], group.QuerySelectorAll(".changes-name").Select(name => name.TextContent));
        Assert.False(group.HasAttribute("open"));
    }

    [Fact]
    public void TheFirstChangedSectionOpensBesideItsDiff()
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanChangesPage> page = RenderAt(context, "/plans/plan-1/changes");

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-section-diff]")));
        Assert.Equal("true", page.Find("[data-section='1']").GetAttribute("aria-current"));
        Assert.Equal("Alpha", page.Find("[data-section-diff] h2").TextContent);
        Assert.Equal("v1", page.Find("[data-compare-from] .select-value").TextContent.Split(' ')[0]);
        Assert.Equal("v2", page.Find("[data-compare-to] .select-value").TextContent.Split(' ')[0]);
        IElement changed = page.FindAll("[data-side-by-side] tbody tr")[2];
        Assert.Equal(["3", "3"], changed.QuerySelectorAll(".sbs-number").Select(cell => cell.TextContent));
        Assert.Equal("one", changed.QuerySelector("[data-side='old'] [data-word]")!.TextContent);
        Assert.Equal("two", changed.QuerySelector("[data-side='new'] [data-word]")!.TextContent);
        Assert.Equal("modified", changed.QuerySelector("[data-side='new']")!.GetAttribute("data-line"));
    }

    [Fact]
    public void QueryChoosesRevisionsAndAnUnchangedSectionOpensItsGroup()
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanChangesPage> page = RenderAt(context, "/plans/plan-1/changes?from=1&to=2&section=2");

        page.WaitForAssertion(() => Assert.Equal("Beta", page.Find("[data-section-diff] h2").TextContent));
        Assert.True(page.Find("[data-unchanged-group]").HasAttribute("open"));
        Assert.Equal("true", page.Find("[data-section='2']").GetAttribute("aria-current"));
        Assert.Empty(page.FindAll("[data-side-by-side] [data-word]"));
    }

    [Fact]
    public void ChoosingARevisionMovesTheAddress()
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanChangesPage> page = RenderAt(context, "/plans/plan-1/changes");
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-compare-from]")));

        page.Find("[data-compare-from] [data-select-trigger]").Click();
        page.FindAll("[data-compare-from] [role='option']")[1].Click();

        NavigationManager navigation = context.Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith("/plans/plan-1/changes?from=2&to=2", navigation.Uri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/plans/plan-1/changes?to=7")]
    [InlineData("/plans/plan-1/changes?from=abc")]
    [InlineData("/plans/missing/changes")]
    public void UnknownRevisionsAreNotFound(string address)
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanChangesPage> page = RenderAt(context, address);

        page.WaitForAssertion(() => Assert.Equal("Not found", page.Find("h1").TextContent));
    }

    [Fact]
    public void DocumentChangesUseTheDocumentRevisions()
    {
        using BunitContext context = BrowseHost.Open(new FakePlans(), new FakeReviews());
        context.Services.AddSingleton<IDocuments>(Documents());
        context.Services.GetRequiredService<NavigationManager>().NavigateTo("/documents/doc-1/changes");
        IRenderedComponent<DocumentChangesPage> page = context.Render<DocumentChangesPage>(parameters =>
            parameters.Add(component => component.Id, "doc-1"));

        page.WaitForAssertion(() => Assert.Equal("Audit", page.Find("h1").TextContent));
        Assert.Equal("/documents/doc-1/changes?from=1&to=2&section=5", page.Find("[data-section='5']").GetAttribute("href"));
        Assert.Equal("/documents/doc-1", page.Find("[data-close-changes]").GetAttribute("href"));
    }

    [Fact]
    public void PlanPageLinksTheSelectedRevisionToItsChanges()
    {
        using BunitContext context = BrowseHost.Open(Plans(), new FakeReviews());
        IRenderedComponent<PlanPage> newest = context.Render<PlanPage>(parameters => parameters.Add(component => component.Id, "plan-1"));
        newest.WaitForAssertion(() =>
            Assert.Equal("/plans/plan-1/changes?to=2", newest.Find("[data-meta] [data-view-changes]").GetAttribute("href")));
        Assert.Equal("Changes since v1", newest.Find("[data-meta] [data-view-changes]").TextContent.Trim());

        IRenderedComponent<PlanPage> first = context.Render<PlanPage>(parameters => parameters
            .Add(component => component.Id, "plan-1")
            .Add(component => component.RevisionId, "rev-1"));
        first.WaitForAssertion(() => Assert.NotNull(first.Find("[data-revision]")));
        Assert.Empty(first.FindAll("[data-view-changes]"));
    }

    [Fact]
    public void DocumentPageLinksTheSelectedRevisionToItsChanges()
    {
        using BunitContext context = BrowseHost.Open(new FakePlans(), new FakeReviews());
        context.Services.AddSingleton<IDocuments>(Documents());
        IRenderedComponent<DocumentPage> page = context.Render<DocumentPage>(parameters => parameters.Add(component => component.Id, "doc-1"));

        page.WaitForAssertion(() =>
            Assert.Equal("/documents/doc-1/changes?to=2", page.Find("[data-meta] [data-view-changes]").GetAttribute("href")));
    }

    [Theory]
    [InlineData("rev-2", "/plans/plan-1/changes?to=2")]
    [InlineData("rev-1", null)]
    [InlineData("d-2", "/documents/doc-1/changes?to=2")]
    public void ReviewPageLinksALaterRevisionToItsChanges(string revisionId, string? expected)
    {
        FakeReviews reviews = new()
        {
            Review = new ReviewDetail(
                new ReviewId("review-1"),
                new Annotate.Reviews.Application.RevisionId(revisionId),
                ReviewStatus.Pending,
                null,
                [],
                [],
                [],
                DateTimeOffset.UnixEpoch,
                null),
        };
        using BunitContext context = BrowseHost.Open(Plans(), reviews);
        context.Services.AddSingleton<IDocuments>(Documents());
        context.Services.AddSingleton<ISelectionReader>(new FakeSelection());
        context.Services.GetRequiredService<NavigationManager>().NavigateTo("/review/review-1");
        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters => parameters.Add(component => component.Id, "review-1"));

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-page-actions] [data-exit-review]")));
        IElement? link = page.FindAll("[data-meta] [data-view-changes]").SingleOrDefault();
        Assert.Equal(expected, link?.GetAttribute("href"));
        Assert.Equal(expected is null ? null : "Changes since v1", link?.TextContent.Trim());
        Assert.Empty(page.FindAll("[data-page-actions] [data-view-changes]"));
    }

    private static FakeDocuments Documents()
    {
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = new DocumentDetail(
            new DocumentId("doc-1"),
            new ProjectId("project-1"),
            "Audit",
            null,
            [new PlanRevision(new RevisionId("d-1"), 1, DateTimeOffset.UnixEpoch), new PlanRevision(new RevisionId("d-2"), 2, DateTimeOffset.UnixEpoch)],
            false,
            false,
            []);
        documents.Revisions["d-1"] = new DocumentRevisionDetail(new RevisionId("d-1"), new DocumentId("doc-1"), 1, Older, null, [], null, null, false);
        documents.Revisions["d-2"] = new DocumentRevisionDetail(new RevisionId("d-2"), new DocumentId("doc-1"), 2, Newer, null, [], "d-1", null, false);
        return documents;
    }

    private static FakePlans Plans()
    {
        FakePlans plans = new();
        plans.PlansById["plan-1"] = new PlanDetail(
            new PlanId("plan-1"),
            new ProjectId("project-1"),
            "Storage",
            null,
            [
                new PlanRevision(new RevisionId("rev-1"), 1, DateTimeOffset.UnixEpoch, new Attribution("Cursor", "model-a", null, null)),
                new PlanRevision(new RevisionId("rev-2"), 2, DateTimeOffset.UnixEpoch, new Attribution("Cursor", "model-a", null, null)),
            ]);
        plans.Revisions["rev-1"] = new RevisionDetail(new RevisionId("rev-1"), new PlanId("plan-1"), 1, Older, null, null, null, [], null);
        plans.Revisions["rev-2"] = new RevisionDetail(new RevisionId("rev-2"), new PlanId("plan-1"), 2, Newer, null, null, null, [], "rev-1");
        return plans;
    }

    private static IRenderedComponent<PlanChangesPage> RenderAt(BunitContext context, string address)
    {
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return context.Render<PlanChangesPage>(parameters => parameters.Add(component => component.Id, address.Split('/')[2]));
    }
}