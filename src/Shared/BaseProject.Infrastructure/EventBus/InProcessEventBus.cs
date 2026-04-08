using BaseProject.SharedKernel.Interfaces;
using MediatR;

namespace BaseProject.Infrastructure.EventBus;

public sealed class InProcessEventBus(IPublisher publisher) : IEventBus
{
    public async Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default)
        where T : class
    {
        if (@event is INotification notification)
        {
            await publisher.Publish(notification, cancellationToken);
        }
    }
}
