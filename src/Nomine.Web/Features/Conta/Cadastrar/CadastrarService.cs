using Microsoft.AspNetCore.Identity;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.Cadastrar;

public sealed class CadastrarService(
    UserManager<Usuario> userManager,
    SignInManager<Usuario> signInManager) : ICadastrarService
{
    public async Task<CadastrarResponse> ExecutarAsync(CadastrarRequest request)
    {
        var nome = request.Nome.Trim();
        var email = request.Email.Trim();

        var usuario = new Usuario
        {
            Nome = nome,
            UserName = email,
            Email = email,
            DataCriacaoUtc = DateTime.UtcNow,
            PreferenciaEstudo = PreferenciaEstudo.CriarPadrao()
        };

        var resultado = await userManager.CreateAsync(usuario, request.Senha);
        if (!resultado.Succeeded)
        {
            var mensagem = string.Join(
                " ",
                resultado.Errors
                    .Select(e => e.Description)
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Distinct());

            throw new RegraNegocioException(
                string.IsNullOrWhiteSpace(mensagem)
                    ? "Não foi possível concluir o cadastro."
                    : mensagem);
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);

        return new CadastrarResponse(usuario.Id, usuario.Nome, usuario.Email!);
    }
}
