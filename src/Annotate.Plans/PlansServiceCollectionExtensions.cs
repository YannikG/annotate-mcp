using Annotate.Plans.Application;
using Annotate.Plans.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Plans;

public sealed record PlansSettings(
    string ConnectionString,
    IReadOnlyList<string> TrustedStoryDomains,
    string? ImageDirectory = null);

public static class PlansServiceCollectionExtensions
{
    public static IServiceCollection AddPlans(this IServiceCollection services, PlansSettings settings)
    {
        services.AddSingleton(settings);
        services.AddDbContextFactory<PlansDbContext>(options =>
            PlansDatabase.Configure(options, settings.ConnectionString));
        services.AddSingleton<ImageStore>();
        services.AddSingleton<IImages>(provider => provider.GetRequiredService<ImageStore>());
        services.AddSingleton<IPlans>(provider => new PlanSubmitter(
            provider.GetRequiredService<IDbContextFactory<PlansDbContext>>(),
            provider.GetRequiredService<PlansSettings>(),
            provider.GetRequiredService<ImageStore>()));
        services.AddSingleton<IDocuments>(provider => new DocumentSubmitter(
            provider.GetRequiredService<IDbContextFactory<PlansDbContext>>(),
            provider.GetRequiredService<ImageStore>()));
        services.AddSingleton<IFolders>(provider => new FolderCatalog(
            provider.GetRequiredService<IDbContextFactory<PlansDbContext>>(),
            provider.GetRequiredService<ImageStore>()));
        return services;
    }
}