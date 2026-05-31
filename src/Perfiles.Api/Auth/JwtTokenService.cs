using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Perfiles.Entidades;
using Perfiles.Negocio.Contratos;

namespace Perfiles.Api.Auth;

public sealed class JwtOpciones
{
    public string Emisor { get; set; } = "perfiles-api";
    public string Audiencia { get; set; } = "perfiles-clients";
    public string ClaveSecreta { get; set; } = string.Empty;
    public int MinutosVigencia { get; set; } = 60;
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOpciones _opciones;
    private readonly ILogger<JwtTokenService> _logger;

    public JwtTokenService(IOptions<JwtOpciones> opciones, ILogger<JwtTokenService> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
        if (_opciones.ClaveSecreta.Length < 32)
        {
            _logger.LogWarning(
                "Jwt:ClaveSecreta esta vacia o es menor a 32 chars. " +
                "Usando fallback solo de DEMO. Configurar via env var Jwt__ClaveSecreta.");
            _opciones.ClaveSecreta = "perfiles_demo_secret_min_32_chars_HS256_!";
        }
    }

    public (string token, DateTime expira) Emitir(Usuario usuario)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opciones.MinutosVigencia);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.IdUsuario.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Correo),
            new("nombreUsuario", usuario.NombreUsuario),
            new("nombreCompleto", usuario.NombreCompleto),
            new(ClaimTypes.Role, usuario.Rol),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.ClaveSecreta));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opciones.Emisor,
            audience: _opciones.Audiencia,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expira,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }

    public TokenValidationParameters ConstruirParametros() => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = _opciones.Emisor,
        ValidAudience = _opciones.Audiencia,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.ClaveSecreta)),
        ClockSkew = TimeSpan.FromSeconds(30),
    };
}
