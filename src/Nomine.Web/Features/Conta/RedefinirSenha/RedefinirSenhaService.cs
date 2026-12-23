using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.RedefinirSenha;

public sealed class RedefinirSenhaService(UserManager<Usuario> userManager) : IRedefinirSenhaService
{
    private const string MensagemTokenInvalido =
        "O link de recuperação é inválido ou já expirou. Solicite uma nova recuperação de senha.";

    public async Task<RedefinirSenhaResponse> ExecutarAsync(RedefinirSenhaRequest request)
    {
        string tokenDecodificado;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(request.Token.Trim());
            tokenDecodificado = Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException)
        {
            throw new RegraNegocioException(MensagemTokenInvalido);
        }

        var usuario = await userManager.FindByEmailAsync(request.Email.Trim());
        if (usuario is null)
        {
            throw new RegraNegocioException(MensagemTokenInvalido);
        }

        var resultado = await userManager.ResetPasswordAsync(usuario, tokenDecodificado, request.NovaSenha);
        if (!resultado.Succeeded)
        {
            var mensagem = string.Join(
                " ",
                resultado.Errors
                    .Select(e => e.Description)
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Distinct());

            throw new RegraNegocioException(
                string.IsNullOrWhiteSpace(mensagem) ? MensagemTokenInvalido : mensagem);
        }

        return new RedefinirSenhaResponse(
            "Sua senha foi redefinida com sucesso. Você já pode entrar com a nova senha.");
    }
}
