using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web.Components.Browse;
using Annotate.Web.Components.Pages;
using Annotate.Web.Components.Review;

using Bunit;

using Microsoft.Extensions.DependencyInjection;

using PlanRevisionId = Annotate.Plans.Application.RevisionId;
using ReviewRevisionId = Annotate.Reviews.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class PageHeaderTests
{
    [Fact]
    public void PlanHeaderHoldsBreadcrumbTitleStateMetaAndEveryPageAction()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 1));
        plans.PlansById["plan-1"] = new PlanDetail(
            new PlanId("plan-1"), new ProjectId("project-1"), "Storage", null,
            [
                new PlanRevision(new PlanRevisionId("rev-1"), 1, At(1)),
                new PlanRevision(new PlanRevisionId("rev-2"), 2, At(3), new Attribution("Claude Code", "opus", null, null)),
            ]);
        plans.Revisions["rev-2"] = new RevisionDetail(
            new PlanRevisionId("rev-2"), new PlanId("plan-1"), 2, "# Storage\n\nKeep one file.\n", null, null, null, [], null,
            new Attribution("Claude Code", "opus", null, null));
        FakeReviews reviews = new();
        reviews.ReviewsByRevision["rev-2"] = Review("rev-2", ReviewStatus.Pending);
        using BunitContext context = BrowseHost.Open(plans, reviews);

        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters => parameters.Add(component => component.Id, "plan-1"));

        page.WaitForAssertion(() =>
        {
            IElement header = page.Find("[data-page-header]");
            Assert.NotNull(header.QuerySelector(".breadcrumb a[href='/projects/project-1']"));
            Assert.Equal("Storage", header.QuerySelector("h1")!.TextContent);
            Assert.Equal("Review open", header.QuerySelector("[data-plan-state='review-open']")!.TextContent);
            IElement meta = header.QuerySelector("[data-meta]")!;
            Assert.Equal("v2 · Claude Code · opus · 03 Oct 2026", MetaLine(meta));
            Assert.Equal("Claude Code · opus", meta.QuerySelector("[data-written-by]")!.TextContent);
            IElement actions = header.QuerySelector("[data-page-actions]")!;
            Assert.NotNull(actions.QuerySelector("[data-revision]"));
            Assert.Equal("/review/review-rev-2", actions.QuerySelector("a[data-continue-review]")!.GetAttribute("href"));
            Assert.NotNull(actions.QuerySelector("[data-overflow-trigger]"));
            Assert.Equal(
                ["Download Markdown", "Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
            Assert.NotNull(actions.QuerySelector("[data-panel-trigger='contents']"));
            Assert.NotNull(actions.QuerySelector("[data-panel-trigger='annotations']"));
            Assert.Empty(page.FindAll("[data-editor-toolbar]"));
            Assert.DoesNotContain("Written by", page.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void DocumentOverflowHoldsDownloadMarkdownMakeReadOnlyMoveArchiveAndDelete()
    {
        FakePlans plans = new();
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = new DocumentDetail(
            new DocumentId("doc-1"), new ProjectId("project-1"), "Audit", null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, At(1))], false, false, []);
        documents.Revisions["rev-1"] = new DocumentRevisionDetail(
            new PlanRevisionId("rev-1"), new DocumentId("doc-1"), 1, "# Audit\n", null, [], null, null, false);
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews());
        context.Services.AddSingleton<IDocuments>(documents);

        IRenderedComponent<DocumentPage> page = context.Render<DocumentPage>(parameters => parameters.Add(component => component.Id, "doc-1"));

        page.WaitForAssertion(() =>
        {
            IElement actions = page.Find("[data-page-header] [data-page-actions]");
            Assert.Equal(
                ["Download Markdown", "Make read-only", "Move", "Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
            Assert.NotNull(actions.QuerySelector("[data-download-report]"));
            Assert.Equal("v1 · 01 Oct 2026", MetaLine(page.Find("[data-meta]")));
        });
    }

    [Fact]
    public async Task EmptyAnnotationsPanelStaysCollapsedUntilToggled()
    {
        using BunitContext context = new();
        IRenderedComponent<RevisionView> view = context.Render<RevisionView>(parameters => parameters
            .Add(component => component.Model, new RevisionViewModel(1, [], "# Storage\n"))
            .Add(component => component.Title, "Revision 1"));

        Assert.Equal("collapsed", view.Find(".review-board").GetAttribute("data-panels"));
        Assert.NotNull(view.Find("[data-side-panel='annotations'] .empty-state"));
        IElement toggle = view.Find("[data-panel-trigger='annotations']");
        Assert.True(toggle.HasAttribute("data-desktop-toggle"));

        await toggle.ClickAsync();

        Assert.Null(view.Find(".review-board").GetAttribute("data-panels"));
        Assert.False(view.Find("[data-panel-trigger='annotations']").HasAttribute("data-desktop-toggle"));
    }

    [Fact]
    public void AnnotationsPanelTakesItsColumnOnceAnAnnotationExists()
    {
        using BunitContext context = new();
        Annotation note = new("note", AnnotationKind.Comment, "Storage", null, "Why?", 0, 2, 9, "");
        IRenderedComponent<RevisionView> view = context.Render<RevisionView>(parameters => parameters
            .Add(component => component.Model, new RevisionViewModel(1, [], "# Storage\n", [note])));

        Assert.Null(view.Find(".review-board").GetAttribute("data-panels"));
        Assert.False(view.Find("[data-panel-trigger='annotations']").HasAttribute("data-desktop-toggle"));
    }

    [Fact]
    public void ReviewHeaderHoldsExitPanelTogglesAndReviewActionsWithNoToolbar()
    {
        using BunitContext context = new();
        ReviewViewModel model = new(
            "Pending", true, true, null, null, null, "# Storage\n", [], [], null, null, null, false, null, "Storage",
            Attribution: new Attribution("Cursor", "grok", null, null), ProjectId: "project-1", ProjectName: "Atlas",
            ExitHref: "/plans/plan-1", RevisionNumber: 3);

        IRenderedComponent<ReviewView> view = context.Render<ReviewView>(parameters => parameters.Add(component => component.Model, model));

        IElement header = view.Find("[data-page-header]");
        Assert.Equal("Storage", header.QuerySelector("h1")!.TextContent);
        Assert.Equal("pending", header.QuerySelector("[data-status]")!.GetAttribute("data-state"));
        Assert.Equal("v3 · Cursor · grok", MetaLine(header.QuerySelector("[data-meta]")!));
        Assert.Equal("/plans/plan-1", header.QuerySelector("[data-page-actions] a[data-exit-review]")!.GetAttribute("href"));
        IElement actions = header.QuerySelector("[data-page-actions]")!;
        Assert.NotNull(actions.QuerySelector("[data-actions] [data-approve]"));
        Assert.NotNull(actions.QuerySelector("[data-actions] [data-request-changes]"));
        Assert.NotNull(actions.QuerySelector("[data-review-actions-trigger]"));
        Assert.NotNull(actions.QuerySelector("[data-panel-trigger='annotations']"));
        Assert.Empty(view.FindAll("[data-editor-toolbar]"));
        Assert.Equal("collapsed", view.Find(".review-board").GetAttribute("data-panels"));
    }

    [Theory]
    [InlineData(ReviewStatus.Pending, new[] { "Review open" })]
    [InlineData(ReviewStatus.ChangesRequested, new[] { "Changes requested" })]
    [InlineData(ReviewStatus.Approved, new[] { "Approved" })]
    [InlineData(null, new string[0])]
    public void PlanCardOpensThePlanAndShowsItsOwnStatus(ReviewStatus? status, string[] badges)
    {
        using BunitContext context = new();
        IRenderedComponent<PlanListItem> card = context.Render<PlanListItem>(parameters => parameters
            .Add(component => component.PlanId, "plan")
            .Add(component => component.Title, "Storage")
            .Add(component => component.Status, status));

        Assert.Equal("/plans/plan", card.Find(".card-title").GetAttribute("href"));
        Assert.Equal(badges, card.FindAll(".badge").Select(badge => badge.TextContent.Trim()));
    }

    // The parts sit apart through the flex gap, so join them as the eye reads them.
    private static string MetaLine(IElement meta) => string.Join(' ', meta.Children.Select(part => part.TextContent.Trim()));

    private static ReviewDetail Review(string revisionId, ReviewStatus status) =>
        new(new ReviewId("review-" + revisionId), new ReviewRevisionId(revisionId), status, null, [], [], [], DateTimeOffset.UnixEpoch, null);

    private static DateTimeOffset At(int day) => new(2026, 10, day, 8, 0, 0, TimeSpan.Zero);
}