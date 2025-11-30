using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Services;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
