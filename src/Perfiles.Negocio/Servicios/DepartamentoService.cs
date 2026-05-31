using Perfiles.Comun.Excepciones;
using Perfiles.Datos.Repositorios;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Negocio.Servicios;

public sealed class DepartamentoService : IDepartamentoService
{
    private readonly DepartamentoRepositorio _repo;
    public DepartamentoService(DepartamentoRepositorio repo) => _repo = repo;

    public Task<IReadOnlyList<Departamento>> ObtenerAsync(int estado, CancellationToken ct)
        => _repo.ObtenerAsync(estado, ct);

    public async Task<Departamento> ObtenerPorIdAsync(int id, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de departamento invalido.");
        var d = await _repo.ObtenerPorIdAsync(id, ct);
        return d ?? throw new ExcepcionNoEncontrado($"Departamento {id} no existe.");
    }

    public Task<(int id, string mensaje)> InsertarAsync(Departamento d, string usuarioActual, CancellationToken ct)
    {
        Validar(d);
        d.UsuarioCreacion = usuarioActual;
        return _repo.InsertarAsync(d, ct);
    }

    public Task<(bool ok, string mensaje)> ActualizarAsync(int id, Departamento d, string usuarioActual, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de departamento invalido.");
        Validar(d);
        d.IdDepartamento = id;
        d.UsuarioModificacion = usuarioActual;
        return _repo.ActualizarAsync(d, ct);
    }

    /// <summary>
    /// El cascade (depto inactivo => empleados inactivos) lo aplica el SP
    /// SP_SSASA_DEPARTAMENTO_CAMBIAR_ESTADO en una sola transaccion. Aqui solo
    /// validamos y delegamos.
    /// </summary>
    public Task<(bool ok, string mensaje)> CambiarEstadoAsync(int id, bool activo, string usuarioActual, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de departamento invalido.");
        return _repo.CambiarEstadoAsync(id, activo, usuarioActual, ct);
    }

    private static void Validar(Departamento d)
    {
        if (string.IsNullOrWhiteSpace(d.Nombre) || d.Nombre.Length > 100)
            throw new ExcepcionValidacion("Nombre requerido, max 100 caracteres.");
        if (d.Descripcion is { Length: > 500 })
            throw new ExcepcionValidacion("Descripcion max 500 caracteres.");
    }
}
