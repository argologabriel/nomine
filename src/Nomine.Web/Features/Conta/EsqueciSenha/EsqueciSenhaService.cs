using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.EsqueciSenha;

public sealed class EsqueciSenhaService(
    UserManager<Usuario> userManager,
    IEmailSender<Usuario> emailSender) : IEsqueciSenhaService
{
    private const string MensagemNeutra =
        "Se o e-mail informado estiver cadastrado, enviaremos as instruções para redefinir sua senha.";

    public async Task<EsqueciSenhaResponse> ExecutarAsync(EsqueciSenhaRequest request, string baseUri)
    {
        var email = request.Email.Trim();
        var usuario = await userManager.FindByEmailAsync(email);

        if (usuario is not null && !string.IsNullOrWhiteSpace(usuario.Email))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(usuario);
            var tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = $"{baseUri.TrimEnd('/')}/conta/redefinir-senha"
                + $"?email={Uri.EscapeDataString(usuario.Email)}"
                + $"&token={Uri.EscapeDataString(tokenCodificado)}";

            await emailSender.SendPasswordResetLinkAsync(usuario, usuario.Email, link);
        }

        return new EsqueciSenhaResponse(MensagemNeutra);
    }
}
