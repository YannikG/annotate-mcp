using Annotate.Markdown;
using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;
using Annotate.Web.Components.Pages;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using PlanRevisionId = Annotate.Plans.Application.RevisionId;
using ReviewRevisionId = Annotate.Reviews.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class DocumentAcceptTests
{
    [Fact]
    public async Task AcceptClosesADocumentReviewAndOpensTheDocument()
    {
        FakeDocuments documents = Documents(readOnly: false);
        FakeReviews reviews = Reviews();
        FakeSelection selection = new() { Next = new TextSelection(0, 2, 7, "Audit") };
        using BunitContext context = Host(documents, reviews, selection);
        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters =>
            parameters.Add(component => component.Id, "review-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-accept]")));

        Assert.Empty(page.FindAll("[data-approve]"));
        Assert.Empty(page.FindAll("[data-auto-close]"));
        Assert.False(page.Find("[data-accept]").HasAttribute("disabled"));

        await page.Find("[data-review]").KeyDownAsync("d");
        Assert.True(page.Find("[data-accept]").HasAttribute("disabled"));
        await page.Find("[data-accept]").ClickAsync();
        Assert.Empty(reviews.Approved);

        await page.Find("[data-review]").KeyDownAsync("u");
        await page.Find("[data-accept]").ClickAsync();

        Assert.Equal(["review-1"], reviews.Approved);
        Assert.Empty(reviews.Changes);
        Assert.EndsWith("/documents/doc-1", context.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AcceptIsRefusedOnceTheDocumentIsReadOnly()
    {
        FakeDocuments documents = Documents(readOnly: false);
        FakeReviews reviews = Reviews();
        using BunitContext context = Host(documents, reviews, new FakeSelection());
        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters =>
            parameters.Add(component => component.Id, "review-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-accept]")));
        documents.Documents["doc-1"] = Document(readOnly: true);

        await page.Find("[data-accept]").ClickAsync();

        Assert.Empty(reviews.Approved);
        Assert.Equal("Document is read-only.", page.Find("[data-notice]").TextContent);
    }

    [Fact]
    public void AnAcceptedRevisionReadsAsAccepted()
    {
        FakeDocuments documents = Documents(readOnly: false);
        FakeReviews reviews = Reviews(ReviewStatus.Approved);
        using BunitContext context = Host(documents, reviews, new FakeSelection());
        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters =>
            parameters.Add(component => component.Id, "review-1"));

        page.WaitForAssertion(() => Assert.Equal("Accepted", page.Find("[data-status]").TextContent));
        Assert.Equal("approved", page.Find("[data-status]").GetAttribute("data-state"));
        Assert.True(page.Find("[data-accept]").HasAttribute("disabled"));
    }

    [Fact]
    public void APlanReviewKeepsApproveAndHasNoAccept()
    {
        FakePlans plans = new();
        plans.Revisions["rev-1"] = new RevisionDetail(
            new PlanRevisionId("rev-1"), new PlanId("plan-1"), 1, "# Storage\n", null, null, null, [], null);
        using BunitContext context = BrowseHost.Open(plans, Reviews());
        context.Services.AddSingleton<ISelectionReader>(new FakeSelection());
        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters =>
            parameters.Add(component => component.Id, "review-1"));

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-approve]")));
        Assert.Empty(page.FindAll("[data-accept]"));
    }

    private static BunitContext Host(FakeDocuments documents, FakeReviews reviews, FakeSelection selection)
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 0));
        BunitContext context = BrowseHost.Open(plans, reviews);
        context.Services.AddSingleton<IDocuments>(documents);
        context.Services.AddSingleton<ISelectionReader>(selection);
        return context;
    }

    private static FakeDocuments Documents(bool readOnly)
    {
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = Document(readOnly);
        documents.Revisions["rev-1"] = new DocumentRevisionDetail(
            new PlanRevisionId("rev-1"),
            new DocumentId("doc-1"),
            1,
            "# Audit\n",
            null,
            [new RevisionBlock("heading", BlockKind.Heading, "Audit", 0, 7, BlockChange.Unchanged, "h")],
            null,
            null,
            false);
        return documents;
    }

    private static FakeReviews Reviews(ReviewStatus status = ReviewStatus.Pending) =>
        new()
        {
            Review = new ReviewDetail(
                new ReviewId("review-1"),
                new ReviewRevisionId("rev-1"),
                status,
                null,
                [],
                [],
                [],
                DateTimeOffset.UnixEpoch,
                null),
        };

    private static DocumentDetail Document(bool readOnly) =>
        new(
            new DocumentId("doc-1"),
            new ProjectId("project-1"),
            "Audit",
            null,
            [],
            false,
            readOnly,
            []);
}