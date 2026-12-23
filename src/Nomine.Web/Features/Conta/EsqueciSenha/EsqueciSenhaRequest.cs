using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Conta.EsqueciSenha;

public sealed class EsqueciSenhaRequest
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    public string Email { get; set; } = string.Empty;
}
