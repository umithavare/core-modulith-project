using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace BaseProject.Infrastructure.Resilience;

public static class ResilienceExtensions
{
    /// <summary>
    /// Adds a resilient HttpClient with retry, circuit breaker, and timeout policies.
    /// Usage: services.AddResilientHttpClient("ServiceName", "https://api.example.com");
    /// Then inject HttpClient via IHttpClientFactory.CreateClient("ServiceName");
    /// </summary>
    public static IHttpClientBuilder AddResilientHttpClient(
        this IServiceCollection services,
        string clientName,
        string? baseAddress = null,
        Action<HttpStandardResilienceOptions>? configureOptions = null)
    {
        var builder = services.AddHttpClient(clientName, client =>
        {
            if (!string.IsNullOrEmpty(baseAddress))
            {
                client.BaseAddress = new Uri(baseAddress);
            }
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        builder.AddStandardResilienceHandler(options =>
        {
            // Retry: 3 attempts with exponential backoff
            options.Retry.MaxRetryAttempts = 3;
            options.Retry.Delay = TimeSpan.FromMilliseconds(500);
            options.Retry.BackoffType = DelayBackoffType.Exponential;
            options.Retry.UseJitter = true;

            // Circuit Breaker: open after failures in 30s window
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            options.CircuitBreaker.MinimumThroughput = 5;
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);

            // Timeout per attempt
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);

            // Total timeout
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);

            configureOptions?.Invoke(options);
        });

        return builder;
    }

    /// <summary>
    /// Adds default resilient HttpClient configured from appsettings.
    /// Reads "HttpClients:{name}" section for BaseAddress.
    /// </summary>
    public static IServiceCollection AddResilientHttpClients(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("HttpClients");
        if (!section.Exists()) return services;

        foreach (var clientConfig in section.GetChildren())
        {
            var name = clientConfig.Key;
            var baseAddress = clientConfig["BaseAddress"];

            services.AddResilientHttpClient(name, baseAddress);
        }

        return services;
    }
}
