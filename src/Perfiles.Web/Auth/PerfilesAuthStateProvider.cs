using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Perfiles.Web.Services;

namespace Perfiles.Web.Auth;

public sealed class PerfilesAuthStateProvider : AuthenticationStateProvider
{
    private readonly TokenStore _tokens;
    public PerfilesAuthStateProvider(TokenStore tokens) => _tokens = tokens;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (string.IsNullOrEmpty(_tokens.Token))
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, _tokens.NombreUsuario ?? string.Empty),
            new("nombreCompleto", _tokens.NombreCompleto ?? string.Empty),
            new(ClaimTypes.Role, _tokens.Rol ?? string.Empty),
        };
        var identity = new ClaimsIdentity(claims, "jwt");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    public void Notificar() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
