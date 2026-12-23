using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public sealed record MaterialEstudoResponse(
    int Id,
    int TopicoId,
    TipoMaterialEstudo Tipo,
    string Nome,
    int TotalUnidades,
    string? UrlExterna,
    int Ordem,
    int UnidadesConcluidas,
    int QuestoesAcertadas,
    decimal TaxaAcertoPercentual,
    decimal PercentualConclusao,
    bool Concluido);
