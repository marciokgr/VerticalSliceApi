using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace VerticalSliceApi.Api.Common.Exceptions;

/// <summary>
/// Handler global de exce\u00e7\u00f5es registrado via <c>AddExceptionHandler</c>.
/// Converte exce\u00e7\u00f5es em <c>ProblemDetails</c> padr\u00e3o (RFC 7807).
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Exce\u00e7\u00e3o n\u00e3o tratada: {Message}", exception.Message);

        var problem = exception switch
        {
            ValidationAppException validation => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Erro de valida\u00e7\u00e3o",
                Detail = validation.Message,
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Extensions = { ["errors"] = validation.Errors }
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Erro interno no servidor",
                Detail = exception.Message,
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1"
            }
        };

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
