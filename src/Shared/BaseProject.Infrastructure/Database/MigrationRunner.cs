using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Database;

/// <summary>
/// Applies pending EF Core migrations for all registered DbContext types at application startup.
/// Each module registers its own DbContext; this service discovers and migrates them all.
/// </summary>
public static class MigrationRunner
{
    public static async Task ApplyMigrationsAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<DbContext>>();

        foreach (var dbContextType in RegisteredDbContextTypes)
        {
            try
            {
                if (scope.ServiceProvider.GetService(dbContextType) is DbContext dbContext)
                {
                    var pending = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
                    var migrations = pending.ToList();

                    if (migrations.Count > 0)
                    {
                        logger.LogInformation(
                            "Applying {Count} migrations for {Context}: {Migrations}",
                            migrations.Count,
                            dbContextType.Name,
                            string.Join(", ", migrations));

                        await dbContext.Database.MigrateAsync(cancellationToken);

                        logger.LogInformation(
                            "Successfully applied migrations for {Context}",
                            dbContextType.Name);
                    }
                    else
                    {
                        logger.LogDebug("No pending migrations for {Context}", dbContextType.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed to apply migrations for {Context}. Application will continue but database may be in an inconsistent state.",
                    dbContextType.Name);
                throw;
            }
        }
    }

    private static readonly List<Type> RegisteredDbContextTypes = [];

    public static void RegisterDbContext<TContext>() where TContext : DbContext
    {
        var type = typeof(TContext);
        if (!RegisteredDbContextTypes.Contains(type))
        {
            RegisteredDbContextTypes.Add(type);
        }
    }
}
