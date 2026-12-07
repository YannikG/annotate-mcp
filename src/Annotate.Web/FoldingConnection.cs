using Microsoft.Data.Sqlite;

namespace Annotate.Web;

/// <summary>
/// Opens a connection that knows <c>annotate_fold</c>, a case fold for the title filter. SQLite's own
/// <c>lower()</c> folds only ASCII, so "Übersicht" would not match "übersicht".
/// </summary>
internal static class FoldingConnection
{
    public static async Task<SqliteConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
    {
        SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        connection.CreateFunction("annotate_fold", (string? text) => text?.ToLowerInvariant(), isDeterministic: true);
        return connection;
    }
}