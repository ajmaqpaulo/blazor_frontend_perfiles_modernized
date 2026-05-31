namespace Perfiles.Web.Services;

/// <summary>
/// Scoped store del JWT del usuario. Reemplaza Session["Token"] del legacy
/// (BasePage.cs) por un servicio inyectado, sin estado global.
/// </summary>
public sealed class TokenStore
{
    public string? Token { get; private set; }
    public string? NombreUsuario { get; private set; }
    public string? NombreCompleto { get; private set; }
    public string? Rol { get; private set; }

    public void Set(string token, string usuario, string nombreCompleto, string rol)
    {
        Token = token;
        NombreUsuario = usuario;
        NombreCompleto = nombreCompleto;
        Rol = rol;
    }

    public void Limpiar()
    {
        Token = null;
        NombreUsuario = null;
        NombreCompleto = null;
        Rol = null;
    }
}
