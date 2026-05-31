namespace Perfiles.Entidades;

/// <summary>
/// Usuario interno usado por el negocio. NO se devuelve al cliente —
/// solo se usa para validar credenciales contra los SPs.
/// </summary>
public sealed class Usuario
{
    public int IdUsuario { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public string Rol { get; set; } = "USUARIO";
}

public sealed class LoginRequest
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed record LoginResponse(
    string Token,
    DateTime ExpiraEn,
    int IdUsuario,
    string NombreUsuario,
    string NombreCompleto,
    string Rol);
