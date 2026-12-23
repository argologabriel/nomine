using System.ComponentModel.DataAnnotations;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public sealed class SalvarMaterialRequest
{
    public int? Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um tópico válido.")]
    public int TopicoId { get; set; }

    [Required(ErrorMessage = "Selecione o tipo do material.")]
    public TipoMaterialEstudo Tipo { get; set; } = TipoMaterialEstudo.Teoria;

    [Required(ErrorMessage = "Informe o nome do material.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "O nome do material deve ter entre 2 e 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Informe um total válido maior que zero.")]
    public int TotalUnidades { get; set; } = 1;

    [StringLength(500, ErrorMessage = "O endereço externo deve ter no máximo 500 caracteres.")]
    public string? UrlExterna { get; set; }
}
