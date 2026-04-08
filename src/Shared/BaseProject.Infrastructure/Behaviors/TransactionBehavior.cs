using MediatR;
using Microsoft.Extensions.Logging;

namespace BaseProject.Infrastructure.Behaviors;

/// <summary>
/// Marker interface for commands that require explicit transactional behavior.
/// Apply this to your command record to opt-in.
/// </summary>
public interface ITransactionalCommand;

/// <summary>
/// Pipeline behavior that logs transactional command execution.
/// Actual transaction commit/rollback is managed by each module's DbContext via UnitOfWork pattern
/// (BaseDbContext.SaveChangesAsync dispatches domain events after save).
/// For explicit multi-step transactions, inject IUnitOfWork in your handler.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(
    ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ITransactionalCommand)
            return await next();

        var requestName = typeof(TRequest).Name;
        logger.LogDebug("[TRANSACTION] Executing transactional command: {RequestName}", requestName);

        try
        {
            var response = await next();
            logger.LogDebug("[TRANSACTION] Completed: {RequestName}", requestName);
            return response;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[TRANSACTION] Failed: {RequestName}", requestName);
            throw;
        }
    }
}
