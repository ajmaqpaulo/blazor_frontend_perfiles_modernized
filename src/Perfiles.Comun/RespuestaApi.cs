namespace Perfiles.Comun;

/// <summary>
/// Sobre estandar de respuesta. Misma shape que el legacy
/// (Exito / Mensaje / Datos / Error / FechaRespuesta) para que clientes
/// existentes sigan funcionando. Diferencias:
///   * FechaRespuesta usa UtcNow (el legacy usaba DateTime.Now).
///   * Es un record con init props (immutable).
/// </summary>
public sealed record RespuestaApi<T>(
    bool Exito,
    string Mensaje,
    T? Datos,
    ErrorApi? Error,
    DateTime FechaRespuesta
)
{
    public static RespuestaApi<T> CrearExitosa(T datos, string mensaje = "Operacion exitosa") =>
        new(true, mensaje, datos, null, DateTime.UtcNow);

    public static RespuestaApi<T> CrearError(
        string mensaje,
        string codigoError = "ERR_GENERAL",
        string? detalle = null,
        IReadOnlyList<ErrorValidacionApi>? errores = null) =>
        new(false, mensaje, default,
            new ErrorApi(codigoError, mensaje, detalle, errores),
            DateTime.UtcNow);
}

public sealed record ErrorApi(
    string Codigo,
    string Mensaje,
    string? Detalle,
    IReadOnlyList<ErrorValidacionApi>? Errores
);

public sealed record ErrorValidacionApi(string Campo, string Mensaje);
