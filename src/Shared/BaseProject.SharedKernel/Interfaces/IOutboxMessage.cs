namespace BaseProject.SharedKernel.Interfaces;

/// <summary>
/// Represents a persisted integration event for the Outbox pattern.
/// Events are saved to the OutboxMessages table within the same transaction,
/// then processed asynchronously by the OutboxProcessor background service.
/// </summary>
public interface IOutboxMessage
{
    Guid Id { get; }
    string Type { get; }
    string Payload { get; }
    DateTime OccurredOn { get; }
    DateTime? ProcessedOn { get; set; }
    string? Error { get; set; }
    int RetryCount { get; set; }
}
