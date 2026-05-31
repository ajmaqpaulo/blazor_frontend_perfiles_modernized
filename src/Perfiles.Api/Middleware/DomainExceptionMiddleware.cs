using Perfiles.Comun;
using Perfiles.Comun.Excepciones;

namespace Perfiles.Api.Middleware;

/// <summary>
/// Catch terminal: traduce ExcepcionBase a JSON con el mismo shape que el
/// legacy `RespuestaApi.CrearError(...)`. Cualquier excepcion no tipada se
/// loguea con stack y se devuelve como ERR_INTERNO sin filtrar detalles.
/// </summary>
public sealed class DomainExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try { await _next(ctx); }
        catch (ExcepcionValidacion ex)
        {
            await EscribirAsync(ctx, ex.CodigoHttp,
                RespuestaApi<object>.CrearError(
                    ex.Message, ex.CodigoError, ex.Detalle,
                    ex.Errores.Select(e => new ErrorValidacionApi(e.Campo, e.Mensaje)).ToList()));
        }
        catch (ExcepcionBase ex)
        {
            await EscribirAsync(ctx, ex.CodigoHttp,
                RespuestaApi<object>.CrearError(ex.Message, ex.CodigoError, ex.Detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepcion no controlada en {Path}", ctx.Request.Path);
            await EscribirAsync(ctx, StatusCodes.Status500InternalServerError,
                RespuestaApi<object>.CrearError(
                    _env.IsDevelopment() ? ex.Message : "Error interno del servidor.",
                    "ERR_INTERNO"));
        }
    }

    private static Task EscribirAsync(HttpContext ctx, int status, object body)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        return ctx.Response.WriteAsJsonAsync(body);
    }
}
