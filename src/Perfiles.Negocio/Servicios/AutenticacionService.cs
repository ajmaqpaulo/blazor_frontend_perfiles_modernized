using Microsoft.Extensions.Logging;
using Perfiles.Comun.Excepciones;
using Perfiles.Datos.Repositorios;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Negocio.Servicios;

/// <summary>
/// Flujo de login:
///   1. Lookup usuario por nombre (UNICA query — la auditoria registra el intento).
///   2. Verifica password con BCrypt (el legacy guardaba en plain o hash custom).
///      Migration story: la columna PASSWORD_HASH ahora guarda BCrypt; usuarios
///      legacy deben hacer un primer login que rehashee.
///   3. Si OK -> emite JWT.
///   4. Audita login exitoso o fallido por IP / user agent.
///   5. Para no leak user enumeration: mensaje IDENTICO si usuario o
///      password fallan ("Usuario o contrasena incorrectos").
/// </summary>
public sealed class AutenticacionService : IAutenticacionService
{
    private readonly UsuarioRepositorio _usuarios;
    private readonly IJwtTokenService _jwt;
    private readonly ILogger<AutenticacionService> _logger;

    public AutenticacionService(UsuarioRepositorio usuarios, IJwtTokenService jwt, ILogger<AutenticacionService> logger)
    {
        _usuarios = usuarios;
        _jwt = jwt;
        _logger = logger;
    }

    public async Task<LoginResponse> AutenticarAsync(LoginRequest req, string? ip, string? userAgent, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.NombreUsuario))
            throw new ExcepcionValidacion("NombreUsuario es requerido.");
        if (string.IsNullOrEmpty(req.Password))
            throw new ExcepcionValidacion("Password es requerido.");

        var usuario = await _usuarios.ObtenerPorNombreAsync(req.NombreUsuario.Trim(), ct);

        if (usuario is null || !usuario.Activo || !VerificarPassword(req.Password, usuario.PasswordHash))
        {
            await _usuarios.RegistrarAuditoriaAsync(
                usuario?.IdUsuario, req.NombreUsuario, "LOGIN_FALLIDO",
                ip, userAgent, "Credenciales invalidas", ct);
            _logger.LogWarning("Login fallido para usuario={Usuario} desde ip={Ip}", req.NombreUsuario, ip);
            throw new ExcepcionCredencialesInvalidas();
        }

        var (token, expira) = _jwt.Emitir(usuario);
        await _usuarios.RegistrarAuditoriaAsync(
            usuario.IdUsuario, usuario.NombreUsuario, "LOGIN_EXITOSO",
            ip, userAgent, null, ct);

        return new LoginResponse(
            Token: token,
            ExpiraEn: expira,
            IdUsuario: usuario.IdUsuario,
            NombreUsuario: usuario.NombreUsuario,
            NombreCompleto: usuario.NombreCompleto,
            Rol: usuario.Rol);
    }

    private static bool VerificarPassword(string plain, string hash)
    {
        // BCrypt es el camino correcto. Si el hash viene en formato legacy
        // (ej. SHA256 hex), se podria detectar aqui y disparar rehash al
        // formato BCrypt — fuera de scope para este showcase.
        try { return BCrypt.Net.BCrypt.Verify(plain, hash); }
        catch { return false; }
    }
}
