using System.Text.Json;
using BaseProject.SharedKernel.Interfaces;

namespace BaseProject.Infrastructure.Outbox;

/// <summary>
/// Represents a persisted integration event in the outbox table.
/// Stored within the same database transaction as the domain operation,
/// ensuring at-least-once delivery of integration events.
/// </summary>
public sealed class OutboxMessage : IOutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Type { get; init; } = string.Empty;
    public string Payload { get; init; } = string.Empty;
    public DateTime OccurredOn { get; init; }
    public DateTime? ProcessedOn { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }

    public static OutboxMessage Create<T>(T @event, IClock? clock = null) where T : class
    {
        return new OutboxMessage
        {
            Type = typeof(T).AssemblyQualifiedName ?? typeof(T).FullName ?? typeof(T).Name,
            Payload = JsonSerializer.Serialize(@event),
            OccurredOn = clock?.UtcNow ?? DateTime.UtcNow
        };
    }
}
