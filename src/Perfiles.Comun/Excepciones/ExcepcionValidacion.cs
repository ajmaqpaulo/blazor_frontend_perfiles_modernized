namespace Perfiles.Comun.Excepciones;

public sealed class ExcepcionValidacion : ExcepcionBase
{
    /// <summary>Lista opcional de errores por campo, igual al shape del legacy.</summary>
    public IReadOnlyList<ErrorValidacionCampo> Errores { get; }

    public ExcepcionValidacion(string mensaje, IReadOnlyList<ErrorValidacionCampo>? errores = null)
        : base("ERR_VALIDACION", 400, mensaje)
    {
        Errores = errores ?? Array.Empty<ErrorValidacionCampo>();
    }
}

public sealed record ErrorValidacionCampo(string Campo, string Mensaje);
