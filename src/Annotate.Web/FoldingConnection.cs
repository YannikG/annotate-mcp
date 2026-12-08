using Microsoft.Data.Sqlite;

namespace Annotate.Web;

/// <summary>
/// Opens a connection that knows <c>annotate_fold</c>, a case fold for the title filter, and <c>annotate_fuzzy</c>, the
/// subsequence score behind the search dialog (NULL for no match). SQLite's own <c>lower()</c> folds only ASCII, so
/// "Übersicht" would not match "übersicht".
/// </summary>
internal static class FoldingConnection
{
    public static async Task<SqliteConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
    {
        SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        connection.CreateFunction("annotate_fold", (string? text) => text?.ToLowerInvariant(), isDeterministic: true);
        connection.CreateFunction("annotate_fuzzy", (string? query, string? text) => FuzzyScore.Of(query, text), isDeterministic: true);
        return connection;
    }
}