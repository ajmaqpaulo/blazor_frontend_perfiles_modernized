using Perfiles.Entidades;

namespace Perfiles.Negocio.Contratos;

public interface IAutenticacionService
{
    Task<LoginResponse> AutenticarAsync(LoginRequest req, string? ip, string? userAgent, CancellationToken ct);
}
