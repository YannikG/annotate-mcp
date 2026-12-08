using Annotate.Web;

namespace Annotate.Web.Tests;

internal sealed class FakeGlobalSearch : IGlobalSearch
{
    public List<string> Queries { get; } = [];

    public Func<string, Task<SearchResults>>? Resolve { get; set; }

    public Task<SearchResults> SearchAsync(string query, CancellationToken cancellationToken)
    {
        Queries.Add(query);
        return Resolve is null ? Task.FromResult(SearchResults.Empty) : Resolve(query);
    }
}