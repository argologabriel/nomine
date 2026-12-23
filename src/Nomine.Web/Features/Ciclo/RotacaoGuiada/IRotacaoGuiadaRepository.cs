using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Sessoes;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public sealed record MateriaRotacaoBruta(
    int Id,
    string Nome,
    string Sigla,
    int Peso,
    int Ordem,
    bool PausadaNoCiclo);

public sealed record BlocoRotacaoBruto(
    int Id,
    int MateriaId,
    int DuracaoMinutos,
    int Ordem);

public sealed record TopicoRotacaoBruto(
    int Id,
    int? TopicoPaiId,
    string Titulo,
    int Ordem);

public sealed record DadosRotacaoBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    PreferenciaEstudo? Preferencia,
    int? CicloId,
    int? BlocoAtualId,
    int NumeroVolta,
    IReadOnlyList<MateriaRotacaoBruta> Materias,
    IReadOnlyList<BlocoRotacaoBruto> Blocos);

public interface IRotacaoGuiadaRepository
{
    Task<DadosRotacaoBrutos?> ObterDadosRotacaoAtivaAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task CriarCicloInicialAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<BlocoGerado> blocos,
        CancellationToken cancellationToken = default);

    Task AnexarBlocosNovasMateriasAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<(int MateriaId, int DuracaoMinutos)> novosBlocos,
        CancellationToken cancellationToken = default);

    Task AtualizarBlocoAtualAsync(
        string usuarioId,
        int concursoId,
        int? blocoAtualId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopicoRotacaoBruto>> ObterTopicosMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<MaterialProgressoBruto> Materiais, IReadOnlyList<ResumoSessoesMaterialBruto> Resumos)> ObterMateriaisEResumosMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default);

    Task<bool> AvancarBlocoAsync(
        string usuarioId,
        int blocoId,
        CancellationToken cancellationToken = default);
}
