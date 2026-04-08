using BaseProject.SharedKernel.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Database;

/// <summary>
/// Discovers and runs all registered IDataSeeder implementations at startup.
/// Seeders run in Order ascending.
/// </summary>
public static class DataSeederRunner
{
    public static async Task RunSeedersAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<IDataSeeder>>();
        var seeders = scope.ServiceProvider.GetServices<IDataSeeder>()
            .OrderBy(s => s.Order)
            .ToList();

        if (seeders.Count == 0)
        {
            logger.LogDebug("No data seeders registered");
            return;
        }

        logger.LogInformation("Running {Count} data seeders", seeders.Count);

        foreach (var seeder in seeders)
        {
            var seederName = seeder.GetType().Name;
            try
            {
                logger.LogDebug("Running seeder: {Seeder}", seederName);
                await seeder.SeedAsync(cancellationToken);
                logger.LogDebug("Completed seeder: {Seeder}", seederName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Seeder {Seeder} failed", seederName);
                throw;
            }
        }

        logger.LogInformation("All data seeders completed successfully");
    }
}
