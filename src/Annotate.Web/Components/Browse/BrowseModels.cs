using Annotate.Web;

namespace Annotate.Web.Components.Browse;

public sealed record HomeViewModel(
    IReadOnlyList<ReviewLink> Pending,
    IReadOnlyList<ReviewLink> Approved,
    IReadOnlyList<ReviewLink> Changes);

public sealed record ReviewLink(
    string ReviewId, string Title, string PlanId, string? ProjectId, string? ProjectName,
    int RevisionNumber, DateTimeOffset Date);

public sealed record ProjectsViewModel(IReadOnlyList<ProjectRow> Projects, IReadOnlyList<ProjectRow> Archived);

public sealed record ProjectRow(string ProjectId, string DisplayName, int PlanCount, string? FolderPath = null);

public sealed record ProjectViewModel(
    string DisplayName,
    string? FolderPath,
    string? Error,
    ProjectPlanListing Listing,
    bool Archived = false,
    ProjectPlanTab Tab = ProjectPlanTab.All,
    int Page = 1);

public sealed record PlanViewModel(
    string Title,
    IReadOnlyList<RevisionRow> Revisions,
    string? SelectedId = null,
    RevisionViewModel? Selected = null,
    ProjectRow? Project = null,
    string? PendingReviewId = null,
    string? ReportError = null,
    string? AttributionNote = null,
    bool Archived = false,
    string? Error = null);

public sealed record RevisionRow(
    string RevisionId, int Number, string CreatedAt, string Status, string? Agent = null, string? Model = null);

public sealed record DocumentViewModel(
    string Title,
    string? ProjectId,
    string? ProjectName,
    string? PendingReviewId,
    bool ReadOnly,
    bool Archived,
    IReadOnlyList<RevisionRow> Revisions,
    string? SelectedId,
    RevisionViewModel? Selected,
    string? Error = null,
    string? ReportError = null,
    IReadOnlyList<Annotate.Plans.Application.FolderSummary>? Folders = null,
    string? DocumentId = null);

public sealed record RevisionViewModel(
    int Number, IReadOnlyList<string> BlockKeys, string Markdown = "",
    IReadOnlyList<Annotate.Reviews.Application.Annotation>? Annotations = null,
    string? Summary = null, string? StoryUrl = null, string? AcceptanceCriteria = null,
    bool Approved = false,
    Annotate.Plans.Application.Attribution? Attribution = null,
    string? PlanId = null,
    string? ReviewId = null,
    DateTimeOffset? CreatedAt = null);

/// <summary>What a changes page compares: a plan or a document, its address, and its revisions by number.</summary>
public sealed record ChangesSubject(
    string Title,
    string Kind,
    string BasePath,
    string? ProjectId,
    string? ProjectName,
    IReadOnlyList<Annotate.Plans.Application.FolderSummary>? Folders,
    IReadOnlyList<Annotate.Plans.Application.PlanRevision> Revisions);

/// <summary>Selected is the 1-based section shown beside the tree, or 0 when neither revision has text.</summary>
public sealed record ChangesViewModel(
    ChangesSubject Subject,
    int From,
    int To,
    IReadOnlyList<Annotate.Plans.Application.ComparedSection> Sections,
    int Selected);