namespace Nomine.Web.Features.Concursos.ListarConcursos;

public interface IListarConcursosService
{
    Task<IReadOnlyList<ConcursoResumoResponse>> ListarAsync(CancellationToken cancellationToken = default);
    Task<ConcursoAtivoResponse?> ObterAtivoAsync(CancellationToken cancellationToken = default);
    Task<ConcursoResumoResponse> CriarAsync(CriarConcursoRequest request, CancellationToken cancellationToken = default);
    Task EditarAsync(EditarConcursoRequest request, CancellationToken cancellationToken = default);
    Task DefinirAtivoAsync(int concursoId, CancellationToken cancellationToken = default);
    Task<bool> ExcluirAsync(int concursoId, CancellationToken cancellationToken = default);
}
