using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Rentura.SharedKernel;

namespace Rentura.Application.Abstractions.Messaging;

internal sealed class LoggingQueryHandlerDecorator<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    private readonly IQueryHandler<TQuery, TResponse> _innerHandler;
    private readonly ILogger<LoggingQueryHandlerDecorator<TQuery, TResponse>> _logger;

    public LoggingQueryHandlerDecorator(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<LoggingQueryHandlerDecorator<TQuery, TResponse>> logger)
    {
        ArgumentNullException.ThrowIfNull(innerHandler);
        ArgumentNullException.ThrowIfNull(logger);

        _innerHandler = innerHandler;
        _logger = logger;
    }

    public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken)
    {
        var queryName = typeof(TQuery).Name;
        var startedAt = Stopwatch.GetTimestamp();

        _logger.LogInformation("Ejecutando consulta {QueryName}", queryName);

        var result = await _innerHandler.Handle(query, cancellationToken);
        var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

        if (result.IsSuccess)
        {
            _logger.LogInformation(
                "Consulta {QueryName} completada en {ElapsedMs:F1} ms",
                queryName,
                elapsedMs);
        }
        else
        {
            _logger.LogWarning(
                "Consulta {QueryName} falló con código {ErrorCode} en {ElapsedMs:F1} ms",
                queryName,
                result.Error.Code,
                elapsedMs);
        }

        return result;
    }
}
