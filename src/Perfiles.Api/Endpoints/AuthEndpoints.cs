using Perfiles.Comun;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/autenticacion").WithTags("Autenticacion");

        group.MapPost("/login", async (
            LoginRequest req,
            IAutenticacionService service,
            HttpContext ctx,
            CancellationToken ct) =>
        {
            var ip = ctx.Connection.RemoteIpAddress?.ToString();
            var ua = ctx.Request.Headers.UserAgent.ToString();
            var resp = await service.AutenticarAsync(req, ip, ua, ct);
            return Results.Ok(RespuestaApi<LoginResponse>.CrearExitosa(resp, "Login exitoso."));
        })
        .AllowAnonymous()
        .WithName("Login");

        return app;
    }
}
