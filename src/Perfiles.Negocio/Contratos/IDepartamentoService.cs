using Perfiles.Entidades;

namespace Perfiles.Negocio.Contratos;

public interface IDepartamentoService
{
    Task<IReadOnlyList<Departamento>> ObtenerAsync(int estado, CancellationToken ct);
    Task<Departamento> ObtenerPorIdAsync(int id, CancellationToken ct);
    Task<(int id, string mensaje)> InsertarAsync(Departamento d, string usuarioActual, CancellationToken ct);
    Task<(bool ok, string mensaje)> ActualizarAsync(int id, Departamento d, string usuarioActual, CancellationToken ct);
    Task<(bool ok, string mensaje)> CambiarEstadoAsync(int id, bool activo, string usuarioActual, CancellationToken ct);
}
