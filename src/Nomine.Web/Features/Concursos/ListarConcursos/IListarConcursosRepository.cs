using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Concursos.ListarConcursos;

public interface IListarConcursosRepository
{
    Task<IReadOnlyList<ConcursoResumoResponse>> ListarPorUsuarioAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<ConcursoAtivoResponse?> ObterAtivoPorUsuarioAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<ConcursoResumoResponse> CriarAsync(
        Concurso concurso,
        CancellationToken cancellationToken = default);

    Task<bool> EditarAsync(
        int concursoId,
        string usuarioId,
        string nome,
        string cargoOrgao,
        string? banca,
        DateOnly? dataProva,
        CancellationToken cancellationToken = default);

    Task<bool> DefinirAtivoAsync(
        int concursoId,
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<(bool Encontrado, bool EraAtivo)> ExcluirAsync(
        int concursoId,
        string usuarioId,
        CancellationToken cancellationToken = default);
}
