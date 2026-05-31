using System.Data;
using Dapper;
using Perfiles.Entidades;

namespace Perfiles.Datos.Repositorios;

public sealed class DepartamentoRepositorio
{
    private readonly ConexionFactory _factory;
    public DepartamentoRepositorio(ConexionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Departamento>> ObtenerAsync(int estado = 0, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_DEPARTAMENTO", null, DbType.Int32);
        p.Add("@ESTADO", estado, DbType.Int32);

        var rows = await conn.QueryAsync<Departamento>(
            new CommandDefinition(
                "SP_SSASA_DEPARTAMENTO_OBTENER", p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: _factory.CommandTimeoutSeconds,
                cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<Departamento?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_DEPARTAMENTO", id, DbType.Int32);
        p.Add("@ESTADO", 0, DbType.Int32);

        var row = await conn.QueryFirstOrDefaultAsync<Departamento>(
            new CommandDefinition(
                "SP_SSASA_DEPARTAMENTO_OBTENER", p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: _factory.CommandTimeoutSeconds,
                cancellationToken: ct));
        return row;
    }

    public async Task<(int id, string mensaje)> InsertarAsync(Departamento d, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@NOMBRE", d.Nombre, DbType.String, size: 100);
        p.Add("@DESCRIPCION", d.Descripcion, DbType.String, size: 500);
        p.Add("@USUARIO_CREACION", d.UsuarioCreacion, DbType.String, size: 50);
        p.Add("@ID_DEPARTAMENTO", dbType: DbType.Int32, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_DEPARTAMENTO_INSERTAR", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<int>("@ID_DEPARTAMENTO"), p.Get<string>("@MENSAJE"));
    }

    public async Task<(bool ok, string mensaje)> ActualizarAsync(Departamento d, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_DEPARTAMENTO", d.IdDepartamento, DbType.Int32);
        p.Add("@NOMBRE", d.Nombre, DbType.String, size: 100);
        p.Add("@DESCRIPCION", d.Descripcion, DbType.String, size: 500);
        p.Add("@USUARIO_MODIFICACION", d.UsuarioModificacion, DbType.String, size: 50);
        p.Add("@RESULTADO", dbType: DbType.Int32, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_DEPARTAMENTO_ACTUALIZAR", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<int>("@RESULTADO") == 1, p.Get<string>("@MENSAJE"));
    }

    /// <summary>
    /// El SP legacy aplica CASCADE: si @ACTIVO = 0, deshabilita el departamento Y
    /// pone en inactivo a todos los empleados asociados, en una sola transaccion.
    /// Esa es la regla del requerimiento.
    /// </summary>
    public async Task<(bool ok, string mensaje)> CambiarEstadoAsync(
        int idDepartamento, bool activo, string? usuarioModificacion, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_DEPARTAMENTO", idDepartamento, DbType.Int32);
        p.Add("@ACTIVO", activo, DbType.Boolean);
        p.Add("@USUARIO_MODIFICACION", usuarioModificacion, DbType.String, size: 50);
        p.Add("@RESULTADO", dbType: DbType.Int32, direction: ParameterDirection.Output);
        p.Add("@MENSAJE", dbType: DbType.String, direction: ParameterDirection.Output, size: 500);

        await conn.ExecuteAsync(new CommandDefinition(
            "SP_SSASA_DEPARTAMENTO_CAMBIAR_ESTADO", p,
            commandType: CommandType.StoredProcedure,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));

        return (p.Get<int>("@RESULTADO") == 1, p.Get<string>("@MENSAJE"));
    }
}
