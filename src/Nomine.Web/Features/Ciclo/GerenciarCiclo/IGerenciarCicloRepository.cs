using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public sealed record MateriaCicloBruta(
    int Id,
    string Nome,
    string Sigla,
    int Peso,
    int Ordem,
    bool PausadaNoCiclo);

public sealed record BlocoCicloBruto(
    int Id,
    int MateriaId,
    int DuracaoMinutos,
    int Ordem);

public sealed record DadosCicloBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    PreferenciaEstudo? Preferencia,
    int? CicloId,
    int? BlocoAtualId,
    int NumeroVolta,
    IReadOnlyList<MateriaCicloBruta> Materias,
    IReadOnlyList<BlocoCicloBruto> Blocos);

public interface IGerenciarCicloRepository
{
    Task<DadosCicloBrutos?> ObterDadosCicloAtivoAsync(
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

    Task<bool> ReordenarBlocosAsync(
        string usuarioId,
        IReadOnlyList<int> blocosIdsOrdenados,
        CancellationToken cancellationToken = default);

    Task<bool> AtualizarDuracaoBlocoAsync(
        string usuarioId,
        int blocoId,
        int duracaoMinutos,
        CancellationToken cancellationToken = default);

    Task<bool> AtualizarPesoMateriaAsync(
        string usuarioId,
        int materiaId,
        int peso,
        CancellationToken cancellationToken = default);

    Task<bool> AlternarPausaMateriaAsync(
        string usuarioId,
        int materiaId,
        bool pausada,
        int duracaoInicialSeSemBlocos,
        CancellationToken cancellationToken = default);

    Task<bool> RegerarCicloAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<BlocoGerado> novosBlocos,
        CancellationToken cancellationToken = default);
}
