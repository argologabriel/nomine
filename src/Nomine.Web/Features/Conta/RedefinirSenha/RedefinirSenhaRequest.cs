using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Conta.RedefinirSenha;

public sealed class RedefinirSenhaRequest
{
    [Required(ErrorMessage = "Informe o e-mail da conta.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "O token de recuperação é inválido ou está ausente.")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a nova senha.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter pelo menos 8 caracteres.")]
    public string NovaSenha { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme a nova senha.")]
    [Compare(nameof(NovaSenha), ErrorMessage = "A confirmação não confere com a nova senha.")]
    public string ConfirmarNovaSenha { get; set; } = string.Empty;
}
