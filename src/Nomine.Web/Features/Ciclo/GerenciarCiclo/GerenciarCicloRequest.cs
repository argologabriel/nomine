using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public sealed class ReordenarBlocosCicloRequest
{
    [Required(ErrorMessage = "Informe a nova ordenação dos blocos do ciclo.")]
    public List<int> BlocosIdsOrdenados { get; set; } = [];
}

public sealed class AtualizarDuracaoBlocoRequest
{
    public int BlocoId { get; set; }

    [Range(30, 90, ErrorMessage = "A duração do bloco deve estar entre 30 e 90 minutos.")]
    public int DuracaoMinutos { get; set; }
}

public sealed class AtualizarPesoMateriaCicloRequest
{
    public int MateriaId { get; set; }

    [Range(1, 5, ErrorMessage = "O peso da matéria deve estar entre 1 e 5.")]
    public int Peso { get; set; }
}

public sealed class AlternarPausaMateriaCicloRequest
{
    public int MateriaId { get; set; }
    public bool Pausada { get; set; }
}
