using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Infrastructure.Services;

internal sealed class DomainEventDispatcher(
    IServiceProvider serviceProvider,
    ILogger<DomainEventDispatcher> logger) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            await DispatchAsync(domainEvent, cancellationToken);
        }
    }

    private async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        try
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            var handlers = serviceProvider.GetServices(handlerType);

            var tasks = handlers
                .Where(handler => handler is not null)
                .Select(handler => InvokeHandlerAsync(handler!, domainEvent, cancellationToken));

            await Task.WhenAll(tasks);

            logger.LogDebug(
                "Domain event {DomainEventType} with ID {DomainEventId} was processed by {HandlerCount} handlers",
                domainEvent.GetType().Name,
                domainEvent.Id,
                handlers.Count());
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Error occurred while dispatching domain event {DomainEventType} with ID {DomainEventId}",
                domainEvent.GetType().Name,
                domainEvent.Id);

            // Don't rethrow to avoid breaking the main flow
            // Domain events are side effects and shouldn't cause transaction rollback
        }
    }

    private static async Task InvokeHandlerAsync(object handler, IDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var method = handler.GetType().GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle));
        if (method?.Invoke(handler, [domainEvent, cancellationToken]) is Task task)
        {
            await task;
        }
    }
}
