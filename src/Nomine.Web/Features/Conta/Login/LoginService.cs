using Microsoft.AspNetCore.Identity;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.Login;

public sealed class LoginService(SignInManager<Usuario> signInManager) : ILoginService
{
    public async Task<LoginResponse> ExecutarAsync(LoginRequest request, string? returnUrl)
    {
        var resultado = await signInManager.PasswordSignInAsync(
            request.Email.Trim(),
            request.Senha,
            request.LembrarMe,
            lockoutOnFailure: false);

        if (!resultado.Succeeded)
        {
            throw new RegraNegocioException("E-mail ou senha inválidos.");
        }

        return new LoginResponse(ResolverUrlLocalSegura(returnUrl));
    }

    private static string ResolverUrlLocalSegura(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        var url = returnUrl.Trim();

        if (!url.StartsWith('/')
            || url.StartsWith("//", StringComparison.Ordinal)
            || url.StartsWith("/\\", StringComparison.Ordinal)
            || url.Contains("://", StringComparison.Ordinal)
            || url.Contains('\r')
            || url.Contains('\n'))
        {
            return "/";
        }

        return Uri.TryCreate(url, UriKind.Relative, out _) ? url : "/";
    }
}
