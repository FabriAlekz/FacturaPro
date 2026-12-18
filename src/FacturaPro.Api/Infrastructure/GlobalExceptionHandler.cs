using FacturaPro.Application.Exceptions;
using FacturaPro.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Infrastructure;

/// <summary>Convierte las excepciones de la aplicación en respuestas ProblemDetails (RFC 7807).</summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Datos inválidos"),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio"),
            NotFoundException => (StatusCodes.Status404NotFound, "No encontrado"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "No autorizado"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Error no controlado");

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception switch
            {
                ValidationException => "Revise los campos indicados.",
                _ when status == 500 => "Ocurrió un error inesperado.",
                _ => exception.Message
            },
            Instance = http.Request.Path
        };
        if (exception is ValidationException ve)
            problem.Extensions["errors"] = ve.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        http.Response.StatusCode = status;
        await http.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
