using System.Globalization;

using Annotate.Plans.Application;

using Microsoft.Data.Sqlite;

namespace Annotate.Web;

/// <summary>The project page's status filter over its documents. Active is every document that is not archived.</summary>
public enum ProjectDocumentTab
{
    Active,
    ReviewOpen,
    ReadOnly,
    Archived,
}

public sealed record ProjectDocumentRow(
    string DocumentId,
    string Title,
    int RevisionNumber,
    DateTimeOffset UpdatedAt,
    bool ReadOnly,
    bool ReviewOpen,
    bool Archived);

public sealed record ProjectDocumentListing(
    int Active,
    int Archived,
    IReadOnlyList<ProjectDocumentRow> Rows,
    int ReviewOpen = 0,
    int ReadOnly = 0)
{
    public static ProjectDocumentListing Empty { get; } = new(0, 0, []);
}

public interface IProjectDocumentPages
{
    public const int PageSize = 20;

    /// <summary>One page of a tab. A non-empty <paramref name="title"/> keeps only documents whose title contains it, ignoring case, in the rows and both counts.</summary>
    Task<ProjectDocumentListing> PageAsync(
        ProjectId project,
        ProjectDocumentTab tab,
        int page,
        string? title,
        CancellationToken cancellationToken);

    /// <summary>The project's documents that are not archived, with no filter: the count beside the Documents tab.</summary>
    Task<int> CountAsync(ProjectId project, CancellationToken cancellationToken);
}

public sealed class SqliteProjectDocumentPages(string connectionString) : IProjectDocumentPages
{
    private const string Newest = """
        WITH newest AS (
            SELECT revision.document_id, revision.id AS revision_id, revision.number
            FROM revisions AS revision
            WHERE revision.document_id IS NOT NULL
              AND revision.number = (
                SELECT MAX(later.number)
                FROM revisions AS later
                WHERE later.document_id = revision.document_id))
        """;

    private const string TitleMatches = "($title IS NULL OR instr(lower(document.title), lower($title)) > 0)";

    private const string ReviewOpen = """
        EXISTS (
            SELECT 1
            FROM revisions AS revision
            JOIN reviews AS review ON review.revision_id = revision.id
            WHERE revision.document_id = document.id AND review.status = 'pending')
        """;

    public async Task<ProjectDocumentListing> PageAsync(
        ProjectId project,
        ProjectDocumentTab tab,
        int page,
        string? title,
        CancellationToken cancellationToken)
    {
        object filter = string.IsNullOrWhiteSpace(title) ? DBNull.Value : title.Trim();
        int requested = page < 1 ? 1 : page;
        int offset = (requested - 1) * IProjectDocumentPages.PageSize;
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        (int active, int archived, int reviewOpen, int readOnly) = await Counts(connection, project.Value, filter, cancellationToken);
        List<ProjectDocumentRow> rows = await Rows(connection, project.Value, tab, offset, filter, cancellationToken);
        return new ProjectDocumentListing(active, archived, rows, reviewOpen, readOnly);
    }

    public async Task<int> CountAsync(ProjectId project, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        (int active, _, _, _) = await Counts(connection, project.Value, DBNull.Value, cancellationToken);
        return active;
    }

    private static async Task<(int Active, int Archived, int ReviewOpen, int ReadOnly)> Counts(
        SqliteConnection connection,
        string project,
        object title,
        CancellationToken cancellationToken)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT
                (SELECT COUNT(*) FROM documents AS document WHERE document.project_id = $project AND document.archived_at IS NULL AND {TitleMatches}),
                (SELECT COUNT(*) FROM documents AS document WHERE document.project_id = $project AND document.archived_at IS NOT NULL AND {TitleMatches}),
                (SELECT COUNT(*) FROM documents AS document WHERE document.project_id = $project AND document.archived_at IS NULL AND {ReviewOpen} AND {TitleMatches}),
                (SELECT COUNT(*) FROM documents AS document WHERE document.project_id = $project AND document.archived_at IS NULL AND document.read_only_at IS NOT NULL AND {TitleMatches})
            """;
        command.Parameters.AddWithValue("$project", project);
        command.Parameters.AddWithValue("$title", title);
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return ((int)reader.GetInt64(0), (int)reader.GetInt64(1), (int)reader.GetInt64(2), (int)reader.GetInt64(3));
    }

    private static async Task<List<ProjectDocumentRow>> Rows(
        SqliteConnection connection,
        string project,
        ProjectDocumentTab tab,
        int offset,
        object title,
        CancellationToken cancellationToken)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = Newest + $"""
            SELECT document.id, document.title, document.updated_at, newest.number,
                   {ReviewOpen},
                   document.read_only_at IS NOT NULL,
                   document.archived_at IS NOT NULL
            FROM documents AS document
            JOIN newest ON newest.document_id = document.id
            WHERE document.project_id = $project
              AND {TitleMatches}
              AND {Status(tab)}
            ORDER BY document.updated_at DESC, document.id ASC
            LIMIT $limit OFFSET $offset
            """;
        command.Parameters.AddWithValue("$project", project);
        command.Parameters.AddWithValue("$limit", IProjectDocumentPages.PageSize);
        command.Parameters.AddWithValue("$offset", offset);
        command.Parameters.AddWithValue("$title", title);
        List<ProjectDocumentRow> rows = [];
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new ProjectDocumentRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(3),
                ReadTime(reader, 2),
                reader.GetInt64(5) != 0,
                reader.GetInt64(4) != 0,
                reader.GetInt64(6) != 0));
        }

        return rows;
    }

    private static string Status(ProjectDocumentTab tab) => tab switch
    {
        ProjectDocumentTab.Archived => "document.archived_at IS NOT NULL",
        ProjectDocumentTab.ReviewOpen => $"document.archived_at IS NULL AND {ReviewOpen}",
        ProjectDocumentTab.ReadOnly => "document.archived_at IS NULL AND document.read_only_at IS NOT NULL",
        _ => "document.archived_at IS NULL",
    };

    private static DateTimeOffset ReadTime(SqliteDataReader reader, int ordinal)
    {
        object value = reader.GetValue(ordinal);
        return value switch
        {
            DateTimeOffset date => date,
            DateTime date => new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)),
            string text => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException("Document time was not recognised."),
        };
    }
}