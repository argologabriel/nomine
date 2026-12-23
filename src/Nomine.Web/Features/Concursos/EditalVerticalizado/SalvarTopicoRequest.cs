using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public sealed class SalvarTopicoRequest
{
    public int? Id { get; set; }
    public int MateriaId { get; set; }
    public int? TopicoPaiId { get; set; }

    [Required(ErrorMessage = "Informe o título do tópico.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "O título deve ter entre 2 e 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;
}
