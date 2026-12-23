using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed class ExtrairEditalTextoRequest
{
    [Required(ErrorMessage = "Cole o texto do conteúdo programático antes de iniciar a extração.")]
    public string TextoConteudoProgramatico { get; set; } = string.Empty;
}
