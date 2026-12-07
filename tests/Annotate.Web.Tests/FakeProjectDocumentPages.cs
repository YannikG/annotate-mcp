using Annotate.Plans.Application;
using Annotate.Web;

namespace Annotate.Web.Tests;

internal sealed class FakeProjectDocumentPages : IProjectDocumentPages
{
    public List<(string Project, ProjectDocumentTab Tab, int Page)> Calls { get; } = [];

    public Func<ProjectDocumentTab, int, ProjectDocumentListing>? Resolve { get; set; }

    public Task<ProjectDocumentListing> PageAsync(
        ProjectId project,
        ProjectDocumentTab tab,
        int page,
        CancellationToken cancellationToken)
    {
        Calls.Add((project.Value, tab, page));
        return Task.FromResult(Resolve?.Invoke(tab, page) ?? ProjectDocumentListing.Empty);
    }
}