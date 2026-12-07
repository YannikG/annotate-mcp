using Annotate.Plans;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans.Tests;

internal sealed class OpenPlans : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private OpenPlans(SqliteConnection connection, string connectionString)
    {
        _connection = connection;
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public static async Task<OpenPlans> Open()
    {
        string connectionString = $"Data Source=file:plans-{Guid.NewGuid():N}?mode=memory&cache=shared";
        SqliteConnection connection = new(connectionString);
        await connection.OpenAsync();
        return new OpenPlans(connection, connectionString);
    }

    public ServiceProvider Plans(IReadOnlyList<string>? trustedStoryDomains = null)
    {
        PlansSettings settings = new(ConnectionString, trustedStoryDomains ?? [], ImageDirectory);
        return new ServiceCollection().AddPlans(settings).BuildServiceProvider();
    }

    public string ImageDirectory { get; } = Path.Combine(Path.GetTempPath(), "annotate-images-" + Guid.NewGuid().ToString("N"));

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
        if (Directory.Exists(ImageDirectory))
        {
            Directory.Delete(ImageDirectory, recursive: true);
        }
    }
}