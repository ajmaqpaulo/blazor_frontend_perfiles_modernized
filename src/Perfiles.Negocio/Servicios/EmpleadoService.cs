using Microsoft.Extensions.Logging;
using Perfiles.Comun.Excepciones;
using Perfiles.Datos.Repositorios;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Negocio.Servicios;

/// <summary>
/// Reglas de negocio del modulo empleados. Validaciones aqui — el
/// controller solo desempaca el HTTP, llama, y devuelve.
/// </summary>
public sealed class EmpleadoService : IEmpleadoService
{
    private readonly EmpleadoRepositorio _repo;
    private readonly ILogger<EmpleadoService> _logger;

    public EmpleadoService(EmpleadoRepositorio repo, ILogger<EmpleadoService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    /// <summary>
    /// El SP legacy SP_SSASA_EMPLEADO_OBTENER tiene un bug en su WHERE:
    /// filtra por `NOMBRE LIKE ...` pero la columna real es `NOMBRES` (con S),
    /// asi que el alias se resuelve a `D.NOMBRE` (departamento) y rompe el
    /// filtro por nombre del empleado. Para no tocar el SP de la base de
    /// datos legacy, pasamos nombre=null al repo y aplicamos el filtro en
    /// memoria sobre el resultado.
    /// </summary>
    public async Task<IReadOnlyList<Empleado>> ObtenerAsync(
        string? nombre, string? sexo, int? idDepartamento, int estado, CancellationToken ct)
    {
        var lista = await _repo.ObtenerAsync(null, idDepartamento, null, sexo, estado, ct);
        if (string.IsNullOrWhiteSpace(nombre)) return lista;

        var token = nombre.Trim();
        return lista
            .Where(e => e.Nombres.Contains(token, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public async Task<Empleado> ObtenerPorIdAsync(int id, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de empleado invalido.");
        var lista = await _repo.ObtenerAsync(idEmpleado: id, ct: ct);
        return lista.Count == 0
            ? throw new ExcepcionNoEncontrado($"El empleado {id} no existe.")
            : lista[0];
    }

    public Task<IReadOnlyList<Empleado>> ObtenerReporteAsync(FiltroReporteEmpleado filtro, CancellationToken ct)
    {
        if (filtro.FechaIngresoDesde is { } d && filtro.FechaIngresoHasta is { } h && d > h)
            throw new ExcepcionValidacion("La fecha desde debe ser menor o igual a la fecha hasta.");
        return _repo.ObtenerReporteAsync(filtro, ct);
    }

    public async Task<(int id, string mensaje)> InsertarAsync(
        Empleado empleado, string usuarioActual, CancellationToken ct)
    {
        Validar(empleado);
        empleado.UsuarioCreacion = usuarioActual;
        var resultado = await _repo.InsertarAsync(empleado, ct);
        _logger.LogInformation("Empleado insertado id={IdEmpleado} dpi={Dpi}", resultado.idEmpleado, empleado.Dpi);
        return resultado;
    }

    public async Task<(bool ok, string mensaje)> ActualizarAsync(
        int id, Empleado empleado, string usuarioActual, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de empleado invalido.");
        empleado.IdEmpleado = id;
        empleado.UsuarioModificacion = usuarioActual;
        Validar(empleado);
        return await _repo.ActualizarAsync(empleado, ct);
    }

    public Task<(bool ok, string mensaje)> CambiarEstadoAsync(
        int id, CambioEstadoEmpleadoRequest req, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de empleado invalido.");
        return _repo.CambiarEstadoAsync(id, req.Activo, req.UsuarioModificacion, ct);
    }

    public Task<(bool ok, string mensaje)> EliminarAsync(int id, CancellationToken ct)
    {
        if (id <= 0) throw new ExcepcionValidacion("Id de empleado invalido.");
        return _repo.EliminarAsync(id, ct);
    }

    private static void Validar(Empleado e)
    {
        var errores = new List<ErrorValidacionCampo>();
        if (string.IsNullOrWhiteSpace(e.Nombres) || e.Nombres.Length > 200)
            errores.Add(new("nombres", "Requerido, max 200 caracteres."));
        if (string.IsNullOrWhiteSpace(e.Dpi) || e.Dpi.Length != 13)
            errores.Add(new("dpi", "DPI debe tener exactamente 13 digitos."));
        if (e.FechaNacimiento >= DateTime.UtcNow.Date)
            errores.Add(new("fechaNacimiento", "Debe ser anterior a hoy."));
        if (e.FechaIngreso >= DateTime.UtcNow.AddDays(1))
            errores.Add(new("fechaIngreso", "No puede ser futura."));
        if (e.Sexo is not ("M" or "F"))
            errores.Add(new("sexo", "Valores validos: M o F."));
        if (e.IdDepartamento <= 0)
            errores.Add(new("idDepartamento", "Requerido."));
        if (errores.Count > 0)
            throw new ExcepcionValidacion("Datos de empleado invalidos.", errores);
    }
}
