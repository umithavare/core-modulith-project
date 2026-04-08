using MediatR;

namespace BaseProject.Infrastructure.EventBus;

/// <summary>
/// Interface marker for integration events at the infrastructure level.
/// Base record class is in SharedKernel.Domain.IntegrationEvent.
/// </summary>
public interface IIntegrationEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}
