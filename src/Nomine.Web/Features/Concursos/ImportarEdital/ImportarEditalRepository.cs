using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed class ImportarEditalRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IImportarEditalRepository
{
    public async Task<ConcursoImportadoResponse> SalvarComoAtivoAsync(
        Concurso concurso,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var agora = DateTime.UtcNow;

        await context.Concursos
            .Where(c => c.UsuarioId == concurso.UsuarioId && c.Ativo)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Ativo, false)
                      .SetProperty(c => c.AtualizadoEmUtc, agora),
                cancellationToken);

        concurso.Ativo = true;
        context.Concursos.Add(concurso);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var totalMaterias = concurso.Materias.Count;
        var totalTopicos = concurso.Materias.Sum(m => m.Topicos.Count);

        return new ConcursoImportadoResponse(
            concurso.Id,
            concurso.Nome,
            totalMaterias,
            totalTopicos);
    }
}
