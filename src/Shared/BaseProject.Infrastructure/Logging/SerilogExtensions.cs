using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Sinks.Elasticsearch;

namespace BaseProject.Infrastructure.Logging;

public static class SerilogExtensions
{
    public static IHostBuilder UseCustomSerilog(this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseSerilog((context, services, loggerConfig) =>
        {
            var environment = context.HostingEnvironment.EnvironmentName;
            var configuration = context.Configuration;

            loggerConfig
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .Enrich.WithEnvironmentName()
                .Enrich.WithMachineName()
                .Enrich.WithProperty("Application", "BaseProject")
                .Enrich.WithProperty("Environment", environment)
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}");

            var elasticUrl = configuration["Elasticsearch:Url"];
            if (!string.IsNullOrEmpty(elasticUrl))
            {
                loggerConfig.WriteTo.Elasticsearch(new ElasticsearchSinkOptions(new Uri(elasticUrl))
                {
                    IndexFormat = $"baseproject-logs-{environment.ToLower()}-{DateTime.UtcNow:yyyy-MM}",
                    AutoRegisterTemplate = true,
                    AutoRegisterTemplateVersion = AutoRegisterTemplateVersion.ESv8,
                    NumberOfShards = 1,
                    NumberOfReplicas = 0
                });
            }
        });
    }
}
