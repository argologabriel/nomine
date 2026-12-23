using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public sealed class SalvarMateriaRequest
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Informe o nome da matéria.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "O nome da matéria deve ter entre 2 e 120 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a sigla da matéria.")]
    [StringLength(15, MinimumLength = 1, ErrorMessage = "A sigla deve ter entre 1 e 15 caracteres.")]
    public string Sigla { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "O peso da matéria deve estar entre 1 e 5.")]
    public int Peso { get; set; } = 3;
}
