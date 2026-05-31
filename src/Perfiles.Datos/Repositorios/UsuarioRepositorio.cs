using System.Data;
using Dapper;
using Perfiles.Entidades;

namespace Perfiles.Datos.Repositorios;

public sealed class UsuarioRepositorio
{
    private readonly ConexionFactory _factory;
    public UsuarioRepositorio(ConexionFactory factory) => _factory = factory;

    /// <summary>
    /// Busca usuario por nombre para autenticacion. Devuelve null si no
    /// existe — el service trata el null y emite ExcepcionCredencialesInvalidas
    /// con MISMO mensaje que cuando el password es invalido (evita user enumeration).
    /// Query inline con alias para mapear NOMBRES->NombreCompleto, EMAIL->Correo,
    /// porque el shape del Usuario del dominio (modernizado) difiere del shape
    /// de las columnas de la tabla legacy.
    /// </summary>
    public async Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario, CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@USUARIO", nombreUsuario, DbType.String, size: 50);

        const string sql = @"
            SELECT
                ID_USUARIO     AS IdUsuario,
                USUARIO        AS NombreUsuario,
                PASSWORD_HASH  AS PasswordHash,
                NOMBRES        AS NombreCompleto,
                EMAIL          AS Correo,
                ACTIVO         AS Activo
            FROM SSASA_USUARIO
            WHERE USUARIO = @USUARIO OR EMAIL = @USUARIO";

        return await conn.QueryFirstOrDefaultAsync<Usuario>(
            new CommandDefinition(
                sql, p,
                commandType: CommandType.Text,
                commandTimeout: _factory.CommandTimeoutSeconds,
                cancellationToken: ct));
    }

    /// <summary>
    /// Registra login exitoso o fallido en SSASA_AUDITORIA_LOGIN.
    /// INSERT inline para no depender de un SP que el legacy no expone.
    /// </summary>
    public async Task RegistrarAuditoriaAsync(
        int? idUsuario, string nombreUsuario, string tipoEvento,
        string? ipDireccion, string? userAgent, string? detalle,
        CancellationToken ct = default)
    {
        using var conn = _factory.Crear();
        var p = new DynamicParameters();
        p.Add("@ID_USUARIO", idUsuario, DbType.Int32);
        p.Add("@USUARIO", nombreUsuario, DbType.String, size: 50);
        p.Add("@TIPO_EVENTO", tipoEvento, DbType.String, size: 50);
        p.Add("@IP_DIRECCION", ipDireccion, DbType.String, size: 50);
        p.Add("@USER_AGENT", userAgent, DbType.String, size: 500);
        p.Add("@DETALLE", detalle, DbType.String, size: 500);

        const string sql = @"
            INSERT INTO SSASA_AUDITORIA_LOGIN
                (ID_USUARIO, USUARIO, TIPO_EVENTO, IP_DIRECCION, USER_AGENT, DETALLE, FECHA_EVENTO)
            VALUES
                (@ID_USUARIO, @USUARIO, @TIPO_EVENTO, @IP_DIRECCION, @USER_AGENT, @DETALLE, GETDATE())";

        await conn.ExecuteAsync(new CommandDefinition(
            sql, p,
            commandType: CommandType.Text,
            commandTimeout: _factory.CommandTimeoutSeconds,
            cancellationToken: ct));
    }
}
