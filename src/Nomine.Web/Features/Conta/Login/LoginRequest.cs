using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Conta.Login;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    public string Senha { get; set; } = string.Empty;

    public bool LembrarMe { get; set; }
}
