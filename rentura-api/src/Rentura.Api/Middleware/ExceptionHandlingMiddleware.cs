namespace Rentura.Api.Middleware;

internal sealed class ExceptionHandlingMiddleware
{
    private const string GenericErrorMessage = "Ocurrió un error inesperado al procesar la solicitud.";

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);

        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug(
                "Solicitud cancelada por el cliente para {Method} {Path}",
                context.Request.Method,
                context.Request.Path);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Excepción no controlada procesando {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();

            var result = Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Error interno del servidor",
                detail: GenericErrorMessage,
                extensions: new Dictionary<string, object?>
                {
                    ["message"] = GenericErrorMessage,
                    ["code"] = "Server.UnexpectedError",
                });

            await result.ExecuteAsync(context);
        }
    }
}
