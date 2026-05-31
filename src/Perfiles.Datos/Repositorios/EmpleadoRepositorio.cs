using System.Data;
using Dapper;
using Perfiles.Entidades;

namespace Perfiles.Datos.Repositorios;

/// <summary>
/// Repositorio de empleados sobre los stored procs SP_SSASA_EMPLEADO_*.
/// Cambios vs el legacy `EmpleadoDatos`:
///   * Dapper en lugar de SqlDataReader manual (90 lineas -> 7).
///   * `async`/`await` end-to-end.
///   * Conexion inyectada via `ConexionFactory`, no estatica.
///   * Parametros tipados con DbType.X (el legacy usaba AddWithValue,
///     que produce parameter sniffing con SQL Server).
///   * Stored procs sin tocar — los mismos SPs del legacy se reusan tal cual.
/// </summary>
public sealed class EmpleadoRepositorio
{
    private readonly ConexionFactory _factory;

    public EmpleadoRepositorio(ConexionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Empleado>> ObtenerAsync(
        int? idEmpleado = null,
        int? idDepartamento = null,
        string? nombre = null,
        string? sexo = null,
        int estado = 0,
        CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var parametros = new DynamicParameters();
        parametros.Add("@ID_EMPLEADO", idEmpleado, DbType.Int32);
        parametros.Add("@ID_DEPARTAMENTO", idDepartamento, DbType.Int32);
        parametros.Add("@NOMBRE", nombre, DbType.String, size: 200);
        parametros.Add("@SEXO", sexo, DbType.String, size: 1);
        parametros.Add("@ESTADO", estado, DbType.Int32);

        var rows = await conn.QueryAsync<Empleado>(
            new CommandDefinition(
                "SP_SSASA_EMPLEADO_OBTENER",
                parametros,
                commandType: CommandType.StoredProcedure,
                commandTimeout: _factory.CommandTimeoutSeconds,
                cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<Empleado>> ObtenerReporteAsync(
        FiltroReporteEmpleado filtro,
        CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var parametros = new DynamicParameters();
        parametros.Add("@ID_DEPARTAMENTO", filtro.IdDepartamento, DbType.Int32);
        parametros.Add("@FECHA_INGRESO_DESDE", filtro.FechaIngresoDesde, DbType.DateTime);
        parametros.Add("@FECHA_INGRESO_HASTA", filtro.FechaIngresoHasta, DbType.DateTime);
        parametros.Add("@ESTADO", filtro.Estado, DbType.Int32);

        var rows = await conn.QueryAsync<Empleado>(
            new CommandDefinition(
                "SP_SSASA_EMPLEADO_REPORTE",
                parametros,
                commandType: CommandType.StoredProcedure,
                commandTimeout: _factory.CommandTimeoutSeconds,
                cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<(int idEmpleado, string mensaje)> InsertarAsync(
        Empleado empleado, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@NOMBRES", empleado.Nombres, DbType.String, size: 200);
        p.Add("@DPI", empleado.Dpi, DbType.String, size: 13);
        p.Add("@FECHA_NACIMIENTO", empleado.FechaNacimiento, DbType.DateTime);
        p.Add("@SEXO", empleado.Sexo, DbType.String, size: 1);
        p.Add("@FECHA_INGRESO", empleado.FechaIngreso, DbType.DateTime);
        p.Add("@DIRECCION", empleado.Direccion, DbType.String, size: 500);
        p.Add("@NIT", empleado.Nit, DbType.String, size: 20);
        p.Add("@ID_DEPARTAMENTO", empleado.IdDepartamento, DbType.Int32);
        p.Add("@USUARIO_CREACION", empleado.UsuarioCreacion, DbType.String, size: 50);
        p.Add("@ID_EMPLEADO", dbType: DbType.Int32, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_EMPLEADO_INSERTAR", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<int>("@ID_EMPLEADO"), p.Get<string>("@MENSAJE"));
    }

    public async Task<(bool resultado, string mensaje)> ActualizarAsync(
        Empleado empleado, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_EMPLEADO", empleado.IdEmpleado, DbType.Int32);
        p.Add("@NOMBRES", empleado.Nombres, DbType.String, size: 200);
        p.Add("@DPI", empleado.Dpi, DbType.String, size: 13);
        p.Add("@FECHA_NACIMIENTO", empleado.FechaNacimiento, DbType.DateTime);
        p.Add("@SEXO", empleado.Sexo, DbType.String, size: 1);
        p.Add("@FECHA_INGRESO", empleado.FechaIngreso, DbType.DateTime);
        p.Add("@DIRECCION", empleado.Direccion, DbType.String, size: 500);
        p.Add("@NIT", empleado.Nit, DbType.String, size: 20);
        p.Add("@ID_DEPARTAMENTO", empleado.IdDepartamento, DbType.Int32);
        p.Add("@USUARIO_MODIFICACION", empleado.UsuarioModificacion, DbType.String, size: 50);
        p.Add("@RESULTADO", dbType: DbType.Boolean, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_EMPLEADO_ACTUALIZAR", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<bool>("@RESULTADO"), p.Get<string>("@MENSAJE"));
    }

    public async Task<(bool resultado, string mensaje)> CambiarEstadoAsync(
        int idEmpleado, bool activo, string? usuarioModificacion, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_EMPLEADO", idEmpleado, DbType.Int32);
        p.Add("@ACTIVO", activo, DbType.Boolean);
        p.Add("@USUARIO_MODIFICACION", usuarioModificacion, DbType.String, size: 50);
        p.Add("@RESULTADO", dbType: DbType.Boolean, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_EMPLEADO_CAMBIAR_ESTADO", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<bool>("@RESULTADO"), p.Get<string>("@MENSAJE"));
    }

    public async Task<(bool resultado, string mensaje)> EliminarAsync(
        int idEmpleado, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_EMPLEADO", idEmpleado, DbType.Int32);
        p.Add("@RESULTADO", dbType: DbType.Boolean, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_EMPLEADO_ELIMINAR", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<bool>("@RESULTADO"), p.Get<string>("@MENSAJE"));
    }
}
