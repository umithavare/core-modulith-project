using MediatR;

namespace BaseProject.SharedKernel.Domain;

/// <summary>
/// Base class for integration events that cross module boundaries.
/// Published via IEventBus (in-process MediatR or MassTransit).
/// </summary>
public abstract record IntegrationEvent : INotification
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
