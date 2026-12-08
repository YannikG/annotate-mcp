using Microsoft.Data.Sqlite;

namespace Annotate.Web;

/// <summary>One match. <paramref name="ProjectName"/> is the project a plan or document belongs to, and null for a project.</summary>
public sealed record SearchHit(string Id, string Title, string? ProjectName, string Href);

public sealed record SearchResults(
    IReadOnlyList<SearchHit> Projects,
    IReadOnlyList<SearchHit> Plans,
    IReadOnlyList<SearchHit> Documents)
{
    public static SearchResults Empty { get; } = new([], [], []);

    public bool IsEmpty => Projects.Count == 0 && Plans.Count == 0 && Documents.Count == 0;
}

public interface IGlobalSearch
{
    public const int PerGroup = 5;

    /// <summary>
    /// The best matches by fuzzy subsequence over project display names, plan titles, and document titles, up to
    /// <see cref="PerGroup"/> in each group. Archived projects, plans, and documents, and the plans and documents of an
    /// archived project, are left out. A blank query finds nothing.
    /// </summary>
    Task<SearchResults> SearchAsync(string query, CancellationToken cancellationToken);
}

public sealed class SqliteGlobalSearch(string connectionString) : IGlobalSearch
{
    private const string ProjectsSql = """
        SELECT id, title, NULL FROM (
            SELECT project.id AS id, project.display_name AS title, project.created_at AS recency,
                   annotate_fuzzy($query, project.display_name) AS score
            FROM projects AS project
            WHERE project.archived_at IS NULL)
        WHERE score IS NOT NULL
        ORDER BY score DESC, recency DESC, title ASC, id ASC
        LIMIT $limit
        """;

    private const string PlansSql = """
        SELECT id, title, project_name FROM (
            SELECT plan.id AS id, plan.title AS title, project.display_name AS project_name, plan.updated_at AS recency,
                   annotate_fuzzy($query, plan.title) AS score
            FROM plans AS plan
            JOIN projects AS project ON project.id = plan.project_id
            WHERE plan.archived_at IS NULL AND project.archived_at IS NULL)
        WHERE score IS NOT NULL
        ORDER BY score DESC, recency DESC, title ASC, id ASC
        LIMIT $limit
        """;

    private const string DocumentsSql = """
        SELECT id, title, project_name FROM (
            SELECT document.id AS id, document.title AS title, project.display_name AS project_name, document.updated_at AS recency,
                   annotate_fuzzy($query, document.title) AS score
            FROM documents AS document
            JOIN projects AS project ON project.id = document.project_id
            WHERE document.archived_at IS NULL AND project.archived_at IS NULL)
        WHERE score IS NOT NULL
        ORDER BY score DESC, recency DESC, title ASC, id ASC
        LIMIT $limit
        """;

    public async Task<SearchResults> SearchAsync(string query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return SearchResults.Empty;
        }

        await using SqliteConnection connection = await FoldingConnection.OpenAsync(connectionString, cancellationToken);
        return new SearchResults(
            await Hits(connection, ProjectsSql, query, "/projects/", cancellationToken),
            await Hits(connection, PlansSql, query, "/plans/", cancellationToken),
            await Hits(connection, DocumentsSql, query, "/documents/", cancellationToken));
    }

    private static async Task<IReadOnlyList<SearchHit>> Hits(
        SqliteConnection connection,
        string sql,
        string query,
        string route,
        CancellationToken cancellationToken)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$query", query);
        command.Parameters.AddWithValue("$limit", IGlobalSearch.PerGroup);
        List<SearchHit> hits = [];
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            string id = reader.GetString(0);
            hits.Add(new SearchHit(id, reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2), route + id));
        }

        return hits;
    }
}