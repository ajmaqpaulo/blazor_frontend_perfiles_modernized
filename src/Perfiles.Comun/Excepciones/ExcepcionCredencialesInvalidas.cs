namespace Perfiles.Comun.Excepciones;

public sealed class ExcepcionCredencialesInvalidas : ExcepcionBase
{
    public ExcepcionCredencialesInvalidas()
        : base("ERR_CREDENCIALES_INVALIDAS", 401, "Usuario o contrasena incorrectos.") { }
}
