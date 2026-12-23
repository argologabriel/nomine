using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Infrastructure.Autenticacao;

public sealed class UsuarioClaimsPrincipalFactory(
    UserManager<Usuario> userManager,
    IOptions<IdentityOptions> optionsAccessor)
    : UserClaimsPrincipalFactory<Usuario>(userManager, optionsAccessor)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        if (!string.IsNullOrWhiteSpace(user.Nome))
        {
            identity.AddClaim(new Claim(ClaimTypes.GivenName, user.Nome));
        }

        return identity;
    }
}
