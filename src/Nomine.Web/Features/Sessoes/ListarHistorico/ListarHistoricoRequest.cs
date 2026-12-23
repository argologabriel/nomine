using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public enum OrdenacaoHistorico
{
    DataMaisRecente = 1,
    DataMaisAntiga = 2,
    MaiorTempo = 3,
    MenorTempo = 4
}

public sealed class ListarHistoricoRequest
{
    public int? MateriaId { get; set; }
    public TipoAtividadeEstudo? TipoAtividade { get; set; }
    public DateOnly? DataInicial { get; set; }
    public DateOnly? DataFinal { get; set; }
    public string? TermoBusca { get; set; }
    public OrdenacaoHistorico Ordenacao { get; set; } = OrdenacaoHistorico.DataMaisRecente;
    public int Pagina { get; set; } = 1;
    public int TamanhoPagina { get; set; } = 20;
}
