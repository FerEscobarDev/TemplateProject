using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.SharedKernel;
using System.Diagnostics;

namespace TemplateProject.Application.Abstractions.Behaviors;

public sealed class LoggingQueryHandlerDecorator<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    private readonly IQueryHandler<TQuery, TResponse> _handler;
    private readonly ILogger<LoggingQueryHandlerDecorator<TQuery, TResponse>> _logger;

    public LoggingQueryHandlerDecorator(
        IQueryHandler<TQuery, TResponse> handler,
        ILogger<LoggingQueryHandlerDecorator<TQuery, TResponse>> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task<Result<TResponse>> Handle(TQuery request, CancellationToken cancellationToken)
    {
        var queryName = typeof(TQuery).Name;

        _logger.LogInformation("Starting query {QueryName}", queryName);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await _handler.Handle(request, cancellationToken);

            stopwatch.Stop();

            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Query {QueryName} completed successfully in {ElapsedMilliseconds}ms",
                    queryName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                _logger.LogWarning(
                    "Query {QueryName} completed with error in {ElapsedMilliseconds}ms. Error: {Error}",
                    queryName,
                    stopwatch.ElapsedMilliseconds,
                    result.Error);
            }

            return result;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            _logger.LogError(exception,
                "Query {QueryName} failed after {ElapsedMilliseconds}ms",
                queryName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }
}
