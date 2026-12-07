using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;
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
    public void PlanHeaderHoldsBreadcrumbTitleStateMetaAndAtMostFourControls()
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
            new PlanRevisionId("rev-2"), new PlanId("plan-1"), 2, "# Storage\n\nKeep one file.\n", null, null, null, [], "rev-1",
            new Attribution("Claude Code", "opus", null, null));
        FakeReviews reviews = new();
        reviews.ReviewsByRevision["rev-2"] = Review("rev-2", ReviewStatus.Pending);
        using BunitContext context = BrowseHost.Open(plans, reviews);
        context.Services.AddSingleton<IClipboard>(new FakeClipboard());

        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters => parameters.Add(component => component.Id, "plan-1"));

        page.WaitForAssertion(() =>
        {
            IElement header = page.Find("[data-page-header]");
            Assert.NotNull(header.QuerySelector(".breadcrumb a[href='/projects/project-1']"));
            Assert.Equal("Storage", header.QuerySelector("h1")!.TextContent);
            Assert.Equal("Review open", header.QuerySelector("[data-plan-state='review-open']")!.TextContent);
            IElement meta = header.QuerySelector("[data-meta]")!;
            Assert.Equal("Claude Code · opus · 03 Oct 2026 · Changes since v1", MetaLine(meta));
            Assert.Equal("Claude Code · opus", meta.QuerySelector("[data-written-by]")!.TextContent);
            Assert.Equal("/plans/plan-1/changes?to=2", meta.QuerySelector("a[data-view-changes]")!.GetAttribute("href"));
            IElement actions = header.QuerySelector("[data-page-actions]")!;
            Assert.Equal(["revision", "annotations", "continue-review", "overflow"], DesktopControls(actions));
            Assert.Equal("/review/review-rev-2", actions.QuerySelector("a[data-continue-review]")!.GetAttribute("href"));
            Assert.Equal(
                ["Download Markdown", "Copy plan ID", "Copy review ID", "Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
            Assert.NotNull(actions.QuerySelector("[data-panel-trigger='contents']:not([data-desktop-toggle])"));
            Assert.Empty(actions.QuerySelectorAll("[data-view-changes], [data-copy-ids], .btn[data-download-report]"));
            Assert.Empty(page.FindAll("[data-editor-toolbar]"));
            Assert.DoesNotContain("Written by", page.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void RevisionDropdownShowsOnlyTheVersionAndKeepsItsName()
    {
        FakePlans plans = new();
        plans.PlansById["plan-1"] = new PlanDetail(
            new PlanId("plan-1"), new ProjectId("project-1"), "Storage", null,
            [new PlanRevision(new PlanRevisionId("rev-3"), 3, At(3), new Attribution("Cursor", "grok", null, null))]);
        plans.Revisions["rev-3"] = new RevisionDetail(
            new PlanRevisionId("rev-3"), new PlanId("plan-1"), 3, "# Storage\n", null, null, null, [], null);
        FakeReviews reviews = new();
        reviews.ReviewsByRevision["rev-3"] = Review("rev-3", ReviewStatus.ChangesRequested);
        using BunitContext context = BrowseHost.Open(plans, reviews);

        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters => parameters.Add(component => component.Id, "plan-1"));

        page.WaitForAssertion(() => Assert.Equal("v3", page.Find("[data-revision] .select-value").TextContent.Trim()));
        IElement label = page.Find("[data-revision] .select-label");
        Assert.Equal("Revision", label.TextContent.Trim());
        Assert.Contains("visually-hidden", label.ClassName, StringComparison.Ordinal);
        Assert.StartsWith(label.Id + " ", page.Find("[data-revision] [data-select-trigger]").GetAttribute("aria-labelledby"), StringComparison.Ordinal);
        Assert.Empty(page.FindAll("[data-meta] [data-view-changes]"));

        page.Find("[data-revision] [data-select-trigger]").Click();

        Assert.Equal("v3 · Changes requested · Cursor · grok", page.Find("[role='option']").TextContent.Trim());
    }

    [Fact]
    public void ApprovedPlanOverflowOffersBothDownloadsFirst()
    {
        FakePlans plans = new();
        plans.PlansById["plan-1"] = new PlanDetail(
            new PlanId("plan-1"), new ProjectId("project-1"), "Storage", null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, At(1))]);
        plans.Revisions["rev-1"] = new RevisionDetail(
            new PlanRevisionId("rev-1"), new PlanId("plan-1"), 1, "# Storage\n", null, null, null, [], null);
        FakeReviews reviews = new();
        reviews.ReviewsByRevision["rev-1"] = Review("rev-1", ReviewStatus.Approved);
        using BunitContext context = BrowseHost.Open(plans, reviews);

        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters => parameters.Add(component => component.Id, "plan-1"));

        page.WaitForAssertion(() =>
        {
            IElement actions = page.Find("[data-page-header] [data-page-actions]");
            Assert.Equal(
                ["Download report", "Download Markdown", "Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
            Assert.NotNull(actions.QuerySelector("[role='menuitem'][data-download-report]"));
            Assert.Equal(["revision", "annotations", "overflow"], DesktopControls(actions));
        });
    }

    [Fact]
    public void DocumentOverflowHoldsBothDownloadsThenReadOnlyMoveArchiveAndDelete()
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
                ["Download report", "Download Markdown", "Make read-only", "Move", "Archive", "Delete"],
                actions.QuerySelectorAll("[role='menuitem']").Select(item => item.TextContent.Trim()));
            Assert.NotNull(actions.QuerySelector("[role='menuitem'][data-download-report]"));
            Assert.Equal(["revision", "annotations", "overflow"], DesktopControls(actions));
            Assert.Equal("01 Oct 2026", MetaLine(page.Find("[data-meta]")));
        });
    }

    [Fact]
    public async Task AnnotationsToggleIsAnIconWithACountThatCollapsesTheColumn()
    {
        using BunitContext context = new();
        Annotation first = new("first", AnnotationKind.Comment, "Storage", null, "Why?", 0, 2, 9, "");
        Annotation second = new("second", AnnotationKind.Comment, "Storage", null, "How?", 0, 2, 9, "");
        IRenderedComponent<RevisionView> view = context.Render<RevisionView>(parameters => parameters
            .Add(component => component.Model, new RevisionViewModel(1, [], "# Storage\n", [first, second])));

        IElement toggle = view.Find("[data-panel-trigger='annotations']");
        Assert.Equal("Annotations (2)", toggle.GetAttribute("aria-label"));
        Assert.Equal("2", toggle.QuerySelector("[data-panel-count]")!.TextContent.Trim());
        Assert.Equal("2", toggle.TextContent.Trim());
        Assert.True(toggle.HasAttribute("data-desktop-toggle"));

        await toggle.ClickAsync();
        Assert.Equal("collapsed", view.Find(".review-board").GetAttribute("data-panels"));

        await view.Find("[data-panel-trigger='annotations']").ClickAsync();
        Assert.Null(view.Find(".review-board").GetAttribute("data-panels"));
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
        Assert.Null(toggle.QuerySelector("[data-panel-count]"));
        Assert.Equal("Annotations", toggle.GetAttribute("aria-label"));

        await toggle.ClickAsync();

        Assert.Null(view.Find(".review-board").GetAttribute("data-panels"));
        Assert.True(view.Find("[data-panel-trigger='annotations']").HasAttribute("data-desktop-toggle"));
    }

    [Fact]
    public void AnnotationsPanelTakesItsColumnOnceAnAnnotationExists()
    {
        using BunitContext context = new();
        Annotation note = new("note", AnnotationKind.Comment, "Storage", null, "Why?", 0, 2, 9, "");
        IRenderedComponent<RevisionView> view = context.Render<RevisionView>(parameters => parameters
            .Add(component => component.Model, new RevisionViewModel(1, [], "# Storage\n", [note])));

        Assert.Null(view.Find(".review-board").GetAttribute("data-panels"));
        Assert.True(view.Find("[data-panel-trigger='annotations']").HasAttribute("data-desktop-toggle"));
    }

    [Fact]
    public void ReviewHeaderHoldsExitPanelTogglesAndReviewActionsWithNoToolbar()
    {
        using BunitContext context = new();
        ReviewViewModel model = new(
            "Pending", true, true, null, null, null, "# Storage\n", [], [], null, null, null, false, null, "Storage",
            Attribution: new Attribution("Cursor", "grok", null, null), ProjectId: "project-1", ProjectName: "Atlas",
            ExitHref: "/plans/plan-1", ChangesHref: "/plans/plan-1/changes?to=3", ParentNumber: 2);

        IRenderedComponent<ReviewView> view = context.Render<ReviewView>(parameters => parameters.Add(component => component.Model, model));

        IElement header = view.Find("[data-page-header]");
        Assert.Equal("Storage", header.QuerySelector("h1")!.TextContent);
        Assert.Equal("pending", header.QuerySelector("[data-status]")!.GetAttribute("data-state"));
        Assert.Equal("Cursor · grok · Changes since v2", MetaLine(header.QuerySelector("[data-meta]")!));
        Assert.Equal("/plans/plan-1/changes?to=3", header.QuerySelector("[data-meta] a[data-view-changes]")!.GetAttribute("href"));
        Assert.Equal("/plans/plan-1", header.QuerySelector("[data-page-actions] a[data-exit-review]")!.GetAttribute("href"));
        IElement actions = header.QuerySelector("[data-page-actions]")!;
        Assert.NotNull(actions.QuerySelector("[data-actions] [data-approve]"));
        Assert.NotNull(actions.QuerySelector("[data-actions] [data-request-changes]"));
        Assert.NotNull(actions.QuerySelector("[data-review-actions-trigger]"));
        Assert.Equal("Annotations", actions.QuerySelector("[data-panel-trigger='annotations']")!.GetAttribute("aria-label"));
        Assert.Empty(actions.QuerySelectorAll("[data-view-changes]"));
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

    // The controls a viewer sees at 1100px and up: a panel trigger without data-desktop-toggle shows only below it.
    private static string[] DesktopControls(IElement actions) => actions.Children
        .Where(control => !control.Matches("[data-panel-trigger]:not([data-desktop-toggle])"))
        .Select(control => control switch
        {
            _ when control.Matches("[data-panel-trigger]") => control.GetAttribute("data-panel-trigger")!,
            _ when control.Matches("[data-revision]") => "revision",
            _ when control.Matches("[data-continue-review]") => "continue-review",
            _ when control.Matches(".overflow-menu") => "overflow",
            _ => control.OuterHtml,
        })
        .ToArray();

    // The parts sit apart through the flex gap, so join them as the eye reads them.
    private static string MetaLine(IElement meta) => string.Join(' ', meta.Children.Select(part => part.TextContent.Trim()));

    private static ReviewDetail Review(string revisionId, ReviewStatus status) =>
        new(new ReviewId("review-" + revisionId), new ReviewRevisionId(revisionId), status, null, [], [], [], DateTimeOffset.UnixEpoch, null);

    private static DateTimeOffset At(int day) => new(2026, 10, day, 8, 0, 0, TimeSpan.Zero);
}