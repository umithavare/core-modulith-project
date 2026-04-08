using BaseProject.Identity.Domain.Repositories;
using BaseProject.Identity.Infrastructure.Persistence;
using BaseProject.Infrastructure.Database;
using BaseProject.Infrastructure.Outbox;
using BaseProject.SharedKernel.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaseProject.Identity.Infrastructure;

public static class IdentityModuleInstaller
{
    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services, IConfiguration configuration)
    {
        // DbContext
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "identity")));

        // Register for auto-migration & outbox processing
        MigrationRunner.RegisterDbContext<IdentityDbContext>();
        OutboxDbContextRegistry.Register<IdentityDbContext>();

        // UnitOfWork
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());

        // Repositories
        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();

        // MediatR handlers
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(IdentityModuleInstaller).Assembly));

        // FluentValidation validators from Application layer
        services.AddValidatorsFromAssemblyContaining
            <BaseProject.Identity.Application.Commands.SyncUser.SyncUserCommandValidator>();

        return services;
    }
}
