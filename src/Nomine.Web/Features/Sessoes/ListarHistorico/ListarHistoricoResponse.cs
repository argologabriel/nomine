using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public sealed record MateriaFiltroHistoricoResponse(
    int Id,
    string Sigla,
    string Nome);

public sealed record ResumoHistoricoResponse(
    int TotalRegistros,
    int TempoTotalMinutos,
    int QuestoesFeitas,
    int QuestoesAcertadas,
    decimal TaxaAcertoPercentual)
{
    public static ResumoHistoricoResponse Zerado => new(0, 0, 0, 0, 0m);
}

public sealed record ItemHistoricoSessaoResponse(
    int Id,
    DateOnly DataSessao,
    int MateriaId,
    string SiglaMateria,
    string NomeMateria,
    int TopicoId,
    string? TopicoPaiTitulo,
    string TopicoTitulo,
    string CaminhoTopico,
    int? MaterialEstudoId,
    string? NomeMaterial,
    TipoMaterialEstudo? TipoMaterial,
    TipoAtividadeEstudo TipoAtividade,
    int DuracaoMinutos,
    int? PaginaInicial,
    int? PaginaFinal,
    int? QuestoesFeitas,
    int? QuestoesAcertadas,
    decimal TaxaAcertoPercentual);

public sealed record ListarHistoricoResponse(
    bool PossuiConcursoAtivo,
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    int TotalSessoesNoConcurso,
    ResumoHistoricoResponse ResumoFiltro,
    int PaginaAtual,
    int TamanhoPagina,
    int TotalPaginas,
    IReadOnlyList<ItemHistoricoSessaoResponse> Itens,
    IReadOnlyList<MateriaFiltroHistoricoResponse> MateriasFiltro);
