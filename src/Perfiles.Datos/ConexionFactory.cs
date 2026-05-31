using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Perfiles.Datos;

internal static class DapperConfig
{
    private static readonly object _lock = new();
    private static bool _initialized;

    // The legacy SPs return columns like ID_EMPLEADO / FECHA_INGRESO; entities
    // use IdEmpleado / FechaIngreso. Enabling this once gives Dapper the
    // snake_case <-> PascalCase auto-mapping, keeping repos free of column
    // aliasing for the common case.
    public static void EnsureInitialized()
    {
        if (_initialized) return;
        lock (_lock)
        {
            if (_initialized) return;
            DefaultTypeMap.MatchNamesWithUnderscores = true;
            _initialized = true;
        }
    }
}

public sealed class OpcionesBaseDatos
{
    public string ConnectionString { get; set; } = string.Empty;
    public int CommandTimeoutSeconds { get; set; } = 30;
}

/// <summary>
/// Factory de conexiones SQL Server. A diferencia del legacy `ConexionBD`,
/// la cadena viene de IConfiguration (appsettings + env + user-secrets):
///   * Cero credenciales en codigo.
///   * Una sola fuente de verdad.
///   * Misma instancia desde DI; no hay singleton estatico.
/// </summary>
public sealed class ConexionFactory
{
    private readonly OpcionesBaseDatos _opciones;

    public ConexionFactory(IOptions<OpcionesBaseDatos> opciones)
    {
        _opciones = opciones.Value;
        if (string.IsNullOrWhiteSpace(_opciones.ConnectionString))
        {
            throw new InvalidOperationException(
                "ConnectionString vacia. Configurar 'BaseDatos:ConnectionString' en appsettings/env/user-secrets.");
        }
        DapperConfig.EnsureInitialized();
    }

    public IDbConnection Crear() => new SqlConnection(_opciones.ConnectionString);

    public int CommandTimeoutSeconds => _opciones.CommandTimeoutSeconds;
}
