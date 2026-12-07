using System.Collections.Concurrent;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Annotate.Plans.Infrastructure;

internal static class PlansDatabase
{
    public const string HistoryTable = "plans_migration_history";

    private static readonly ConcurrentDictionary<string, Lazy<Task>> Migrated = new(StringComparer.Ordinal);

    public static void Configure(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseSqlite(
            connectionString,
            sqlite => sqlite.MigrationsHistoryTable(HistoryTable));
    }

    /// <summary>Whether a save failed on a unique index, as when two writers add the same folder or project at once.</summary>
    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraint };

    private const int UniqueConstraint = 2067;

    public static async Task EnsureMigratedAsync(DbContext db, CancellationToken cancellationToken)
    {
        string key = db.GetType().FullName + "\n" + db.Database.GetDbConnection().ConnectionString;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Lazy<Task> lazy = Migrated.GetOrAdd(
                key,
                _ => new Lazy<Task>(() => db.Database.MigrateAsync(cancellationToken)));
            try
            {
                await lazy.Value.WaitAsync(cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                Migrated.TryRemove(new KeyValuePair<string, Lazy<Task>>(key, lazy));
                throw;
            }
        }
    }
}