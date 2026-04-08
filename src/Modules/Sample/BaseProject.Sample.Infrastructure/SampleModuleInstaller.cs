using BaseProject.Infrastructure.Database;
using BaseProject.Infrastructure.Outbox;
using BaseProject.Sample.Domain.Repositories;
using BaseProject.Sample.Infrastructure.Persistence;
using BaseProject.SharedKernel.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaseProject.Sample.Infrastructure;

public static class SampleModuleInstaller
{
    public static IServiceCollection AddSampleModule(
        this IServiceCollection services, IConfiguration configuration)
    {
        // DbContext
        services.AddDbContext<SampleDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "sample")));

        // Register for auto-migration & outbox processing
        MigrationRunner.RegisterDbContext<SampleDbContext>();
        OutboxDbContextRegistry.Register<SampleDbContext>();

        // UnitOfWork
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SampleDbContext>());

        // Repositories
        services.AddScoped<ISampleRepository, SampleRepository>();

        // MediatR handlers
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(SampleModuleInstaller).Assembly));

        // FluentValidation
        services.AddValidatorsFromAssemblyContaining
            <BaseProject.Sample.Application.Commands.CreateSample.CreateSampleCommandValidator>();

        return services;
    }
}
