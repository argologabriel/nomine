using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public sealed class AvancarBlocoCicloRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Informe um bloco válido para avançar a rotação.")]
    public int BlocoId { get; set; }

    public bool Concluido { get; set; }
}
