using AspNetCoreRateLimit;
using BaseProject.Infrastructure.Auth;
using BaseProject.Infrastructure.Behaviors;
using BaseProject.Infrastructure.Caching;
using BaseProject.Infrastructure.EventBus;
using BaseProject.Infrastructure.HealthChecks;
using BaseProject.Infrastructure.Clock;
using BaseProject.Infrastructure.Notifications;
using BaseProject.Infrastructure.Outbox;
using BaseProject.Infrastructure.Resilience;
using BaseProject.Infrastructure.Storage;
using BaseProject.SharedKernel.Interfaces;
using FluentValidation;
using Mapster;
using MapsterMapper;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;

namespace BaseProject.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Clock (use IClock instead of DateTime.UtcNow for testability)
        services.AddSingleton<IClock, SystemClock>();

        // Auth
        services.AddKeycloakAuth(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUserService>();

        // MediatR Behaviors
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        // Event Bus (in-process by default)
        services.AddScoped<IEventBus, InProcessEventBus>();

        // Redis Cache
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "BaseProject:";
            });
            services.AddSingleton<ICacheService, RedisCacheService>();
        }

        // MassTransit + RabbitMQ
        var rabbitHost = configuration["RabbitMQ:Host"];
        if (!string.IsNullOrEmpty(rabbitHost))
        {
            services.AddMassTransit(x =>
            {
                x.SetKebabCaseEndpointNameFormatter();

                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(rabbitHost, configuration["RabbitMQ:VirtualHost"] ?? "/", h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });

                    cfg.ConfigureEndpoints(context);
                });
            });
        }

        // MinIO
        var minioEndpoint = configuration["MinIO:Endpoint"];
        if (!string.IsNullOrEmpty(minioEndpoint))
        {
            services.AddMinio(configureClient => configureClient
                .WithEndpoint(minioEndpoint)
                .WithCredentials(
                    configuration["MinIO:AccessKey"] ?? "minioadmin",
                    configuration["MinIO:SecretKey"] ?? "minioadmin123")
                .WithSSL(false)
                .Build());

            services.AddSingleton<IFileStorage, MinioFileStorage>();
        }

        // Rate Limiting
        services.AddMemoryCache();
        services.Configure<IpRateLimitOptions>(configuration.GetSection("IpRateLimit"));
        services.AddInMemoryRateLimiting();
        services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

        // Health Checks
        services.AddCustomHealthChecks(configuration);

        // Notification Service (default: log-only, replace with SMTP/SendGrid in production)
        services.AddSingleton<INotificationService, LogEmailService>();

        // Resilient HTTP clients from config
        services.AddResilientHttpClients(configuration);

        // Outbox Processor (background service for at-least-once event delivery)
        services.AddHostedService<OutboxProcessor>();

        // Idempotency Middleware (prevents duplicate POST/PUT/PATCH side effects)
        services.AddScoped<Middleware.IdempotencyMiddleware>();

        // Mapster (object mapping)
        var mapsterConfig = TypeAdapterConfig.GlobalSettings;
        mapsterConfig.Scan(AppDomain.CurrentDomain.GetAssemblies());
        services.AddSingleton(mapsterConfig);
        services.AddScoped<IMapper, ServiceMapper>();

        // Swagger
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "BaseProject API",
                Version = "v1",
                Description = "Modular Monolith Base Project API"
            });

            options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                Description = "Enter your JWT token"
            });

            options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
            {
                {
                    new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Reference = new Microsoft.OpenApi.Models.OpenApiReference
                        {
                            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });

            // Group by module
            options.TagActionsBy(api =>
            {
                var routeTemplate = api.RelativePath ?? string.Empty;
                var firstSegment = routeTemplate.Split('/').Skip(2).FirstOrDefault() ?? "General";
                return [char.ToUpper(firstSegment[0]) + firstSegment[1..]];
            });
        });

        return services;
    }
}
