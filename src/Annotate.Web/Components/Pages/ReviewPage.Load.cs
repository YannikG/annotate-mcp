using Annotate.Plans.Application;
using Annotate.Reviews.Application;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Components.Pages;

public partial class ReviewPage
{
    public const string PrerenderedLoadKey = "review-page-load";

    private static readonly TimeSpan HandoverLife = TimeSpan.FromSeconds(30);

    [Inject]
    private PersistentComponentState State { get; set; } = default!;

    private PersistingComponentStateSubscription persisting;

    private ReviewLoad? prerendered;

    private ReviewLoad? lastLoad;

    protected override void OnInitialized()
    {
        if (State.TryTakeFromJson(PrerenderedLoadKey, out string? token)
            && token is not null
            && Services.GetService<IMemoryCache>() is IMemoryCache cache
            && cache.TryGetValue(Handover(token), out ReviewLoad? load))
        {
            cache.Remove(Handover(token));
            prerendered = load;
        }

        persisting = State.RegisterOnPersisting(PersistLoad);
    }

    // The prerender hands its load to the interactive page in server memory and puts only a token in the page:
    // the load itself can be far larger than the circuit's first message may be. A paused circuit reloads
    // instead, because its drafts may have moved on since this load.
    private Task PersistLoad()
    {
        if (lastLoad is not null && !RendererInfo.IsInteractive && Services.GetService<IMemoryCache>() is IMemoryCache cache)
        {
            string token = Guid.NewGuid().ToString("N");
            cache.Set(Handover(token), lastLoad, HandoverLife);
            State.PersistAsJson(PrerenderedLoadKey, token);
        }

        return Task.CompletedTask;
    }

    private static (Type, string) Handover(string token) => (typeof(ReviewLoad), token);

    private ReviewLoad? TakePrerendered()
    {
        ReviewLoad? load = prerendered;
        prerendered = null;
        return load?.Id == Id ? load : null;
    }

    private async Task<ReviewLoad?> Load()
    {
        ReviewDetail? review;
        RevisionDetail? found;
        try
        {
            review = await Reviews.FindAsync(new ReviewId(Id), CancellationToken.None);
            if (review is null)
            {
                notFound = true;
                return null;
            }

            found = await Plans.RevisionAsync(
                new Annotate.Plans.Application.RevisionId(review.RevisionId.Value),
                CancellationToken.None);
        }
        catch (Exception)
        {
            failed = true;
            return null;
        }

        if (found is null)
        {
            DocumentReviewLoad document = await DocumentReviewLoad.Load(
                Services, Navigation, review.RevisionId.Value, CancellationToken.None);
            if (document.Redirected)
            {
                return null;
            }

            if (document.Missing || document.Revision is null)
            {
                failed = true;
                return null;
            }

            return lastLoad = new ReviewLoad(
                Id, review, document.Revision, false, document.Title, document.ProjectId, document.ProjectName, document.LockedKeys, false,
                document.ParentNumber);
        }

        bool close = await Preferences.ReadAsync(CancellationToken.None);
        string title = "";
        string? project = null;
        string? projectLabel = null;
        int? parentNumber = null;
        try
        {
            PlanDetail? plan = await Plans.PlanAsync(found.PlanId, CancellationToken.None);
            if (plan is not null)
            {
                ProjectSummary? summary = await Plans.ProjectAsync(plan.ProjectId, CancellationToken.None);
                title = plan.Title;
                parentNumber = ParentNumbers.Of(plan.Revisions, found.ParentRevisionId);
                project = summary?.ProjectId.Value;
                projectLabel = summary?.DisplayName;
            }
        }
        catch (Exception)
        {
            title = "";
            project = null;
            projectLabel = null;
            parentNumber = null;
        }

        return lastLoad = new ReviewLoad(Id, review, found, true, title, project, projectLabel, [], close, parentNumber);
    }

    private void Apply(ReviewLoad load)
    {
        ReviewDetail review = load.Review;
        revision = load.Revision;
        foreach (Annotation annotation in review.Annotations)
        {
            (annotation.BlockKey is null ? drafts : threads).Add(annotation);
        }

        draftSaveStatus = review.Status == ReviewStatus.Pending && drafts.Count > 0 ? "Draft saved" : null;
        status = review.Status;
        reviewCreatedAt = review.CreatedAt;
        pending = review.Status == ReviewStatus.Pending;
        prompts.Load(review.Prompts, review.Answers);
        allowApprove = load.AllowApprove;
        documentId = load.AllowApprove ? null : load.Revision.PlanId.Value;
        planTitle = load.Title;
        projectId = load.ProjectId;
        projectName = load.ProjectName;
        autoClose = load.AutoClose;
        parentNumber = load.ParentNumber;
        foreach (string key in load.LockedKeys)
        {
            lockedBlocks.Add(key);
        }
    }

    internal sealed record ReviewLoad(
        string Id,
        ReviewDetail Review,
        RevisionDetail Revision,
        bool AllowApprove,
        string Title,
        string? ProjectId,
        string? ProjectName,
        IReadOnlyList<string> LockedKeys,
        bool AutoClose,
        int? ParentNumber = null);
}