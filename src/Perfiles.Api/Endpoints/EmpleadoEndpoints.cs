using System.Security.Claims;
using Perfiles.Comun;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Api.Endpoints;

public static class EmpleadoEndpoints
{
    public static IEndpointRouteBuilder MapEmpleados(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/empleado")
            .WithTags("Empleado")
            .RequireAuthorization();

        group.MapGet("/", async (
            string? nombre, string? sexo, int? idDepartamento, int estado,
            IEmpleadoService service, CancellationToken ct) =>
        {
            var lista = await service.ObtenerAsync(nombre, sexo, idDepartamento, estado, ct);
            return Results.Ok(RespuestaApi<IReadOnlyList<Empleado>>.CrearExitosa(
                lista, "Empleados obtenidos exitosamente."));
        });

        group.MapGet("/{id:int}", async (int id, IEmpleadoService service, CancellationToken ct) =>
        {
            var emp = await service.ObtenerPorIdAsync(id, ct);
            return Results.Ok(RespuestaApi<Empleado>.CrearExitosa(emp));
        });

        group.MapGet("/reporte", async (
            int? idDepartamento, DateTime? fechaDesde, DateTime? fechaHasta, int estado,
            IEmpleadoService service, CancellationToken ct) =>
        {
            var filtro = new FiltroReporteEmpleado(idDepartamento, fechaDesde, fechaHasta, estado);
            var lista = await service.ObtenerReporteAsync(filtro, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(
                new { datos = lista, totalRegistros = lista.Count },
                "Reporte generado exitosamente."));
        });

        group.MapPost("/", async (
            Empleado empleado, ClaimsPrincipal user,
            IEmpleadoService service, CancellationToken ct) =>
        {
            var usuario = user.FindFirstValue("nombreUsuario") ?? "sistema";
            var (id, mensaje) = await service.InsertarAsync(empleado, usuario, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(
                new { IdEmpleado = id, Mensaje = mensaje }, mensaje));
        });

        group.MapPut("/{id:int}", async (
            int id, Empleado empleado, ClaimsPrincipal user,
            IEmpleadoService service, CancellationToken ct) =>
        {
            var usuario = user.FindFirstValue("nombreUsuario") ?? "sistema";
            var (ok, mensaje) = await service.ActualizarAsync(id, empleado, usuario, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(new { ok }, mensaje));
        });

        group.MapPatch("/{id:int}/estado", async (
            int id, CambioEstadoEmpleadoRequest req,
            IEmpleadoService service, CancellationToken ct) =>
        {
            var (ok, mensaje) = await service.CambiarEstadoAsync(id, req, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(new { ok }, mensaje));
        });

        group.MapDelete("/{id:int}", async (
            int id, IEmpleadoService service, CancellationToken ct) =>
        {
            var (ok, mensaje) = await service.EliminarAsync(id, ct);
            return Results.Ok(RespuestaApi<object>.CrearExitosa(new { ok }, mensaje));
        });

        return app;
    }
}
