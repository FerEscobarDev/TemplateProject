using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.SharedKernel;
using System.Diagnostics;

namespace TemplateProject.Application.Abstractions.Behaviors;

public sealed class LoggingCommandHandlerDecorator<TCommand> : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private readonly ICommandHandler<TCommand> _handler;
    private readonly ILogger<LoggingCommandHandlerDecorator<TCommand>> _logger;

    public LoggingCommandHandlerDecorator(
        ICommandHandler<TCommand> handler,
        ILogger<LoggingCommandHandlerDecorator<TCommand>> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task<Result> Handle(TCommand request, CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).Name;

        _logger.LogInformation("Starting command {CommandName}", commandName);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await _handler.Handle(request, cancellationToken);

            stopwatch.Stop();

            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Command {CommandName} completed successfully in {ElapsedMilliseconds}ms",
                    commandName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                _logger.LogWarning(
                    "Command {CommandName} completed with error in {ElapsedMilliseconds}ms. Error: {Error}",
                    commandName,
                    stopwatch.ElapsedMilliseconds,
                    result.Error);
            }

            return result;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            _logger.LogError(exception,
                "Command {CommandName} failed after {ElapsedMilliseconds}ms",
                commandName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }
}

public sealed class LoggingCommandHandlerDecorator<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly ICommandHandler<TCommand, TResponse> _handler;
    private readonly ILogger<LoggingCommandHandlerDecorator<TCommand, TResponse>> _logger;

    public LoggingCommandHandlerDecorator(
        ICommandHandler<TCommand, TResponse> handler,
        ILogger<LoggingCommandHandlerDecorator<TCommand, TResponse>> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    public async Task<Result<TResponse>> Handle(TCommand request, CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).Name;

        _logger.LogInformation("Starting command {CommandName}", commandName);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await _handler.Handle(request, cancellationToken);

            stopwatch.Stop();

            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Command {CommandName} completed successfully in {ElapsedMilliseconds}ms",
                    commandName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                _logger.LogWarning(
                    "Command {CommandName} completed with error in {ElapsedMilliseconds}ms. Error: {Error}",
                    commandName,
                    stopwatch.ElapsedMilliseconds,
                    result.Error);
            }

            return result;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            _logger.LogError(exception,
                "Command {CommandName} failed after {ElapsedMilliseconds}ms",
                commandName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }
}
