namespace Perfiles.Comun.Excepciones;

/// <summary>
/// Base de la jerarquia de excepciones de dominio. Hereda directamente del
/// legacy: cada subclase declara su CodigoHttp + CodigoError, el handler
/// global las traduce a JSON estable con ProblemDetails + requestId.
/// </summary>
public abstract class ExcepcionBase : Exception
{
    public int CodigoHttp { get; }
    public string CodigoError { get; }
    public string? Detalle { get; }

    protected ExcepcionBase(string codigoError, int codigoHttp, string mensaje, string? detalle = null)
        : base(mensaje)
    {
        CodigoError = codigoError;
        CodigoHttp = codigoHttp;
        Detalle = detalle;
    }
}
