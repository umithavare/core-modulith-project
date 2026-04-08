using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BaseProject.Infrastructure.HealthChecks;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddCustomHealthChecks(
        this IServiceCollection services, IConfiguration configuration)
    {
        var builder = services.AddHealthChecks();

        var pgConnection = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(pgConnection))
        {
            builder.AddNpgSql(pgConnection, name: "postgresql", tags: ["db", "ready"]);
        }

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            builder.AddRedis(redisConnection, name: "redis", tags: ["cache", "ready"]);
        }

        var rabbitHost = configuration["RabbitMQ:Host"];
        if (!string.IsNullOrEmpty(rabbitHost))
        {
            builder.AddRabbitMQ(
                async (sp) =>
                {
                    var factory = new RabbitMQ.Client.ConnectionFactory
                    {
                        HostName = rabbitHost,
                        UserName = configuration["RabbitMQ:Username"] ?? "guest",
                        Password = configuration["RabbitMQ:Password"] ?? "guest"
                    };
                    return await factory.CreateConnectionAsync();
                },
                name: "rabbitmq",
                tags: ["messaging", "ready"]);
        }

        var elasticUrl = configuration["Elasticsearch:Url"];
        if (!string.IsNullOrEmpty(elasticUrl))
        {
            builder.AddElasticsearch(elasticUrl, name: "elasticsearch", tags: ["logging", "ready"]);
        }

        return services;
    }

    public static IEndpointRouteBuilder MapCustomHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() });
            }
        });

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
        });

        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            }
        });

        return endpoints;
    }
}
