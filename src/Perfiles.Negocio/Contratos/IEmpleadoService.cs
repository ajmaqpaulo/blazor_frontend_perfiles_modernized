using Perfiles.Entidades;

namespace Perfiles.Negocio.Contratos;

public interface IEmpleadoService
{
    Task<IReadOnlyList<Empleado>> ObtenerAsync(string? nombre, string? sexo, int? idDepartamento, int estado, CancellationToken ct);
    Task<Empleado> ObtenerPorIdAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Empleado>> ObtenerReporteAsync(FiltroReporteEmpleado filtro, CancellationToken ct);
    Task<(int id, string mensaje)> InsertarAsync(Empleado empleado, string usuarioActual, CancellationToken ct);
    Task<(bool ok, string mensaje)> ActualizarAsync(int id, Empleado empleado, string usuarioActual, CancellationToken ct);
    Task<(bool ok, string mensaje)> CambiarEstadoAsync(int id, CambioEstadoEmpleadoRequest req, CancellationToken ct);
    Task<(bool ok, string mensaje)> EliminarAsync(int id, CancellationToken ct);
}
