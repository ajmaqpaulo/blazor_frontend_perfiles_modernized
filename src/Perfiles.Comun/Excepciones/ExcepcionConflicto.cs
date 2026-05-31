namespace Perfiles.Comun.Excepciones;

public sealed class ExcepcionConflicto : ExcepcionBase
{
    public ExcepcionConflicto(string mensaje)
        : base("ERR_CONFLICTO", 409, mensaje) { }
}
