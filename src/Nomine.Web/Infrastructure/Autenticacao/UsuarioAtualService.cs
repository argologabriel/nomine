using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Infrastructure.Autenticacao;

public sealed class UsuarioAtualService(AuthenticationStateProvider authenticationStateProvider)
    : IUsuarioAtualService
{
    public async Task<string> ObterUsuarioIdObrigatorioAsync()
    {
        var estado = await authenticationStateProvider.GetAuthenticationStateAsync();
        var usuario = estado.User;

        if (usuario.Identity?.IsAuthenticated != true)
        {
            throw new AcessoNegadoException("Sessão não autenticada. Faça login para continuar.");
        }

        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            throw new AcessoNegadoException("Não foi possível identificar o usuário autenticado.");
        }

        return usuarioId;
    }

    public async Task<string> ObterNomeExibicaoAsync()
    {
        var estado = await authenticationStateProvider.GetAuthenticationStateAsync();
        var usuario = estado.User;

        if (usuario.Identity?.IsAuthenticated != true)
        {
            return string.Empty;
        }

        return usuario.FindFirstValue(ClaimTypes.GivenName)
            ?? usuario.Identity.Name
            ?? "Estudante";
    }
}
