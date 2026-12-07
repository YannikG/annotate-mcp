using System.IO.Compression;
using System.Text;

using AngleSharp.Dom;

using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;
using Annotate.Web.Components.Pages;

using Bunit;

using Microsoft.Extensions.DependencyInjection;

using PlanRevisionId = Annotate.Plans.Application.RevisionId;
using ReviewRevisionId = Annotate.Reviews.Application.RevisionId;

namespace Annotate.Web.Tests;

public sealed class MarkdownDownloadPageTests
{
    private const string ImageId = "0b6a5c1e-3f2d-4c8e-9a71-5d2b8e4f6a10";

    [Fact]
    public async Task PlanOverflowMenuDownloadsThePendingRevisionAsMarkdown()
    {
        FakePlans plans = Plan("# Plan\n\nKeep it short – über.\n");
        RecordingReport report = new();
        using BunitContext context = BrowseHost.Open(plans, Reviews(ReviewStatus.Pending));
        context.Services.AddSingleton<IReportScript>(report);
        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters =>
            parameters.Add(component => component.Id, "plan-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-page-actions] [data-download-markdown]")));

        IElement item = page.Find("[data-download-markdown]");
        Assert.Equal("Download Markdown", item.TextContent.Trim());
        Assert.Empty(page.FindAll("[data-download-report]"));
        await item.ClickAsync();

        DownloadedFile file = Assert.Single(report.Files);
        Assert.Equal("plan.md", file.FileName);
        Assert.Equal("text/markdown;charset=utf-8", file.ContentType);
        Assert.Equal(Encoding.UTF8.GetBytes("# Plan\n\nKeep it short – über.\n"), file.Bytes);
        Assert.Empty(report.Downloads);
        Assert.Empty(page.FindAll("[data-report-error]"));
    }

    [Fact]
    public async Task PlanWithAStoredImageDownloadsAZip()
    {
        string reference = ImageReference.Reference(ImageId, 1);
        FakePlans plans = Plan($"# Plan\n\n![diagram]({reference})\n");
        RecordingReport report = new();
        using BunitContext context = BrowseHost.Open(plans, Reviews(ReviewStatus.Approved));
        context.Services.AddSingleton<IReportScript>(report);
        context.Services.AddSingleton<IImages>(new StoredImages(reference, new ImageFile([1, 2, 3], "image/png")));
        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters =>
            parameters.Add(component => component.Id, "plan-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-download-markdown]")));

        await page.Find("[data-download-markdown]").ClickAsync();

        DownloadedFile file = Assert.Single(report.Files);
        Assert.Equal("plan.zip", file.FileName);
        Assert.Equal("application/zip", file.ContentType);
        using ZipArchive archive = new(new MemoryStream(file.Bytes), ZipArchiveMode.Read);
        Assert.Equal(["plan.md", $"images/{ImageId}-v1.png"], archive.Entries.Select(entry => entry.FullName));
    }

    [Fact]
    public async Task FailedMarkdownDownloadShowsAnAlert()
    {
        using BunitContext context = BrowseHost.Open(Plan("# Plan\n"), Reviews(ReviewStatus.Pending));
        context.Services.AddSingleton<IReportScript>(new RecordingReport { Failure = "disk full" });
        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters =>
            parameters.Add(component => component.Id, "plan-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-download-markdown]")));

        await page.Find("[data-download-markdown]").ClickAsync();

        IElement alert = page.Find("[data-report-error]");
        Assert.Equal("alert", alert.GetAttribute("role"));
        Assert.Equal("disk full", alert.TextContent);
    }

    [Fact]
    public void PlanWithoutRevisionsOffersNoMarkdownDownload()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 1));
        plans.PlansById["plan-1"] = new PlanDetail(new PlanId("plan-1"), new ProjectId("project-1"), "Storage", null, []);
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews());
        IRenderedComponent<PlanPage> page = context.Render<PlanPage>(parameters =>
            parameters.Add(component => component.Id, "plan-1"));

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-archive]")));
        Assert.Empty(page.FindAll("[data-download-markdown]"));
    }

    [Fact]
    public async Task DocumentOverflowMenuDownloadsTheSelectedRevisionAsMarkdown()
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 0));
        FakeDocuments documents = new();
        documents.Documents["doc-1"] = new DocumentDetail(
            new DocumentId("doc-1"), new ProjectId("project-1"), "Audit", null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, DateTimeOffset.UnixEpoch)], false, false, []);
        documents.Revisions["rev-1"] = new DocumentRevisionDetail(
            new PlanRevisionId("rev-1"), new DocumentId("doc-1"), 1, "# Audit\n\nFirst draft.\n", null, [], null, null, false);
        RecordingReport report = new();
        using BunitContext context = BrowseHost.Open(plans, new FakeReviews());
        context.Services.AddSingleton<IDocuments>(documents);
        context.Services.AddSingleton<IReportScript>(report);
        IRenderedComponent<DocumentPage> page = context.Render<DocumentPage>(parameters =>
            parameters.Add(component => component.Id, "doc-1"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-page-actions] [data-download-markdown]")));

        await page.Find("[data-download-markdown]").ClickAsync();

        DownloadedFile file = Assert.Single(report.Files);
        Assert.Equal("document.md", file.FileName);
        Assert.Equal("text/markdown;charset=utf-8", file.ContentType);
        Assert.Equal(Encoding.UTF8.GetBytes("# Audit\n\nFirst draft.\n"), file.Bytes);
    }

    private static FakePlans Plan(string markdown)
    {
        FakePlans plans = new();
        plans.Projects.Add(new ProjectSummary(new ProjectId("project-1"), "Atlas", "/work/atlas", 1));
        plans.PlansById["plan-1"] = new PlanDetail(
            new PlanId("plan-1"),
            new ProjectId("project-1"),
            "Storage",
            null,
            [new PlanRevision(new PlanRevisionId("rev-1"), 1, DateTimeOffset.UnixEpoch)]);
        plans.Revisions["rev-1"] = new RevisionDetail(
            new PlanRevisionId("rev-1"), new PlanId("plan-1"), 1, markdown, null, null, null, [], null);
        return plans;
    }

    private static FakeReviews Reviews(ReviewStatus status)
    {
        FakeReviews reviews = new();
        reviews.ReviewsByRevision["rev-1"] = new ReviewDetail(
            new ReviewId("review-1"), new ReviewRevisionId("rev-1"), status, null, [], [], [], DateTimeOffset.UnixEpoch, null);
        return reviews;
    }

    private sealed class StoredImages(string reference, ImageFile file) : IImages
    {
        public Task<ImageOutcome> AddAsync(AddImage request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ImageFile?> ReadAsync(string imageId, int version, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyDictionary<string, ImageFile>> ReferencedAsync(string markdown, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, ImageFile>>(
                markdown.Contains(reference, StringComparison.Ordinal)
                    ? new Dictionary<string, ImageFile> { [reference] = file }
                    : new Dictionary<string, ImageFile>());

        public Task SweepAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}