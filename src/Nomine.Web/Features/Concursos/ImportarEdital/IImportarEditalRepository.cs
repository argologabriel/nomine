using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public interface IImportarEditalRepository
{
    Task<ConcursoImportadoResponse> SalvarComoAtivoAsync(
        Concurso concurso,
        CancellationToken cancellationToken = default);
}
