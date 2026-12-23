using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed class ExtrairEditalTextoRequest
{
    [Required(ErrorMessage = "Cole o texto do conteúdo programático antes de iniciar a extração.")]
    public string TextoConteudoProgramatico { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "O cargo alvo deve ter no máximo 150 caracteres.")]
    public string? CargoAlvo { get; set; }
}
