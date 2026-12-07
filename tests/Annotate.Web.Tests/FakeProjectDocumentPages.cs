using Annotate.Plans.Application;
using Annotate.Web;

namespace Annotate.Web.Tests;

internal sealed class FakeProjectDocumentPages : IProjectDocumentPages
{
    public List<string?> Titles { get; } = [];

    public List<string?> Folders { get; } = [];

    public List<(string Project, ProjectDocumentTab Tab, int Page)> Calls { get; } = [];

    public Func<ProjectDocumentTab, int, ProjectDocumentListing>? Resolve { get; set; }

    public Task<ProjectDocumentListing> PageAsync(
        ProjectId project,
        ProjectDocumentTab tab,
        int page,
        string? title,
        string? folder,
        CancellationToken cancellationToken)
    {
        Calls.Add((project.Value, tab, page));
        Titles.Add(title);
        Folders.Add(folder);
        return Task.FromResult(Resolve?.Invoke(tab, page) ?? ProjectDocumentListing.Empty);
    }

    public Task<int> CountAsync(ProjectId project, CancellationToken cancellationToken) =>
        Task.FromResult((Resolve?.Invoke(ProjectDocumentTab.Active, 1) ?? ProjectDocumentListing.Empty).Active);
}