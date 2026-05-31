using Perfiles.Entidades;

namespace Perfiles.Negocio.Contratos;

/// <summary>
/// Contrato del emisor de tokens. La implementacion vive en Perfiles.Api
/// porque depende de System.IdentityModel.Tokens.Jwt — separamos la
/// interface aqui para no acoplar el Negocio a esa libreria.
/// </summary>
public interface IJwtTokenService
{
    (string token, DateTime expira) Emitir(Usuario usuario);
}
