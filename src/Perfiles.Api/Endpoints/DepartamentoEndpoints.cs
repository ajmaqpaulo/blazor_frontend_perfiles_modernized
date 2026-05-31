using System.Security.Claims;
using Perfiles.Comun;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Api.Endpoints;

public static class DepartamentoEndpoints
{
    public static IEndpointRouteBuilder MapDepartamentos(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/departamento")
            .WithTags("Departamento")
            .RequireAuthorization();

        group.MapGet("/", async (int estado, IDepartamentoService service, CancellationToken ct) =>
        {
            var lista = await service.ObtenerAsync(estado, ct);
            return Results.Ok(RespuestaApi<IReadOnlyList<Departamento>>.CrearExitosa(
                lista, "Departamentos obtenidos exitosamente."));
        });

        group.MapGet("/{id:int}", async (int id, IDepartamentoService service, CancellationToken ct) =>
        {
            var d = await service.ObtenerPorIdAsync(id, ct);
            return Results.Ok(RespuestaApi<Departamento>.CrearExitosa(d));
        });

        group.MapPost("/", async (
            Departamento d, ClaimsPrincipal user,
            IDepartamentoService service, CancellationToken ct) =>
        {
            var usuario = user.FindFirstValue("nombreUsuario") ?? "sistema";
            var (id, mensaje) = await service.InsertarAsync(d, usuario, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(
                new { IdDepartamento = id, Mensaje = mensaje }, mensaje));
        });

        group.MapPut("/{id:int}", async (
            int id, Departamento d, ClaimsPrincipal user,
            IDepartamentoService service, CancellationToken ct) =>
        {
            var usuario = user.FindFirstValue("nombreUsuario") ?? "sistema";
            var (ok, mensaje) = await service.ActualizarAsync(id, d, usuario, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(new { ok }, mensaje));
        });

        group.MapPatch("/{id:int}/estado", async (
            int id, CambioEstadoDepartamentoRequest req, ClaimsPrincipal user,
            IDepartamentoService service, CancellationToken ct) =>
        {
            var usuario = req.UsuarioModificacion
                ?? user.FindFirstValue("nombreUsuario")
                ?? "sistema";
            var (ok, mensaje) = await service.CambiarEstadoAsync(id, req.Activo, usuario, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(new { ok }, mensaje));
        });

        return app;
    }
}

public sealed record CambioEstadoDepartamentoRequest(bool Activo, string? UsuarioModificacion);
