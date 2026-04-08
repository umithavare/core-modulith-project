using System.Text.Json;
using BaseProject.SharedKernel.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Outbox;

/// <summary>
/// Background service that periodically polls OutboxMessages tables across all module DbContexts,
/// deserializes unprocessed events, and publishes them via MediatR.
/// Ensures at-least-once delivery of integration events.
/// </summary>
public sealed class OutboxProcessor(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private const int MaxRetries = 3;
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Outbox processor started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing outbox messages");
            }

            await Task.Delay(PollingInterval, stoppingToken);
        }

        logger.LogInformation("Outbox processor stopped");
    }

    private async Task ProcessOutboxMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        foreach (var dbContextType in OutboxDbContextRegistry.RegisteredTypes)
        {
            if (scope.ServiceProvider.GetService(dbContextType) is not DbContext dbContext)
                continue;

            var messages = await dbContext.Set<OutboxMessage>()
                .Where(m => m.ProcessedOn == null && m.RetryCount < MaxRetries)
                .OrderBy(m => m.OccurredOn)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (messages.Count == 0) continue;

            var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

            foreach (var message in messages)
            {
                try
                {
                    var eventType = Type.GetType(message.Type);
                    if (eventType is null)
                    {
                        logger.LogWarning("Unknown event type: {Type}", message.Type);
                        message.Error = $"Unknown type: {message.Type}";
                        message.ProcessedOn = clock.UtcNow;
                        continue;
                    }

                    var @event = JsonSerializer.Deserialize(message.Payload, eventType);
                    if (@event is INotification notification)
                    {
                        await publisher.Publish(notification, cancellationToken);
                    }

                    message.ProcessedOn = clock.UtcNow;
                    message.Error = null;

                    logger.LogDebug(
                        "Processed outbox message {Id} of type {Type}",
                        message.Id, message.Type);
                }
                catch (Exception ex)
                {
                    message.RetryCount++;
                    message.Error = ex.Message;

                    logger.LogWarning(ex,
                        "Failed to process outbox message {Id} (retry {Retry}/{Max})",
                        message.Id, message.RetryCount, MaxRetries);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}

/// <summary>
/// Registry for DbContext types that contain OutboxMessage entities.
/// Each module DbContext that includes outbox support should register itself here.
/// </summary>
public static class OutboxDbContextRegistry
{
    internal static readonly List<Type> RegisteredTypes = [];

    public static void Register<TContext>() where TContext : DbContext
    {
        var type = typeof(TContext);
        if (!RegisteredTypes.Contains(type))
        {
            RegisteredTypes.Add(type);
        }
    }
}
