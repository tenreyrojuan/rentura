using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Rentura.SharedKernel;

namespace Rentura.Application.Abstractions.Messaging;

internal sealed class LoggingCommandHandlerDecorator<TCommand> : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private readonly ICommandHandler<TCommand> _innerHandler;
    private readonly ILogger<LoggingCommandHandlerDecorator<TCommand>> _logger;

    public LoggingCommandHandlerDecorator(
        ICommandHandler<TCommand> innerHandler,
        ILogger<LoggingCommandHandlerDecorator<TCommand>> logger)
    {
        ArgumentNullException.ThrowIfNull(innerHandler);
        ArgumentNullException.ThrowIfNull(logger);

        _innerHandler = innerHandler;
        _logger = logger;
    }

    public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
    {
        var commandName = typeof(TCommand).Name;
        var startedAt = Stopwatch.GetTimestamp();

        _logger.LogInformation("Ejecutando comando {CommandName}", commandName);

        var result = await _innerHandler.Handle(command, cancellationToken);
        var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

        if (result.IsSuccess)
        {
            _logger.LogInformation(
                "Comando {CommandName} completado en {ElapsedMs:F1} ms",
                commandName,
                elapsedMs);
        }
        else
        {
            _logger.LogWarning(
                "Comando {CommandName} falló con código {ErrorCode} en {ElapsedMs:F1} ms",
                commandName,
                result.Error.Code,
                elapsedMs);
        }

        return result;
    }
}
