namespace Perfiles.Comun.Excepciones;

public sealed class ExcepcionNoEncontrado : ExcepcionBase
{
    public ExcepcionNoEncontrado(string mensaje)
        : base("ERR_NO_ENCONTRADO", 404, mensaje) { }
}
