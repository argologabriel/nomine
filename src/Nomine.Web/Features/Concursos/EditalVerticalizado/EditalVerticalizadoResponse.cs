using Nomine.Web.Features.Sessoes;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public sealed record MetricasNivelResponse(
    int TempoEstudadoMinutos,
    int QuestoesFeitas,
    decimal TaxaAcertoPercentual,
    decimal ConclusaoMateriaisPercentual)
{
    public static MetricasNivelResponse Zerada => new(0, 0, 0m, 0m);
}

public sealed record TopicoEditalResponse(
    int Id,
    int MateriaId,
    int? TopicoPaiId,
    string Titulo,
    int Ordem,
    bool EhNoFolha,
    bool PossuiSessoesOuMateriais,
    MetricasNivelResponse Metricas,
    IReadOnlyList<MaterialEstudoResponse> Materiais,
    IReadOnlyList<TopicoEditalResponse> Subtopicos);

public sealed record MateriaEditalResponse(
    int Id,
    string Nome,
    string Sigla,
    int Peso,
    int Ordem,
    MetricasNivelResponse Metricas,
    IReadOnlyList<TopicoEditalResponse> Topicos);

public sealed record EditalVerticalizadoResponse(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    MetricasNivelResponse MetricasGerais,
    IReadOnlyList<MateriaEditalResponse> Materias);

public sealed record EditalDadosBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    IReadOnlyList<MateriaBruta> Materias,
    IReadOnlyList<TopicoBruto> Topicos,
    IReadOnlyList<MaterialProgressoBruto> Materiais,
    IReadOnlyList<ResumoSessoesTopicoBruto> ResumosSessoes);

public sealed record MateriaBruta(
    int Id,
    string Nome,
    string Sigla,
    int Peso,
    int Ordem);

public sealed record TopicoBruto(
    int Id,
    int MateriaId,
    int? TopicoPaiId,
    string Titulo,
    int Ordem);
