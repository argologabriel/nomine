using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;

namespace Nomine.Web.Features.Desempenho.ResumoInicial;

public sealed class ResumoInicialRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IResumoInicialRepository
{
    public async Task<DadosResumoInicialBrutos?> ObterDadosResumoAtivoAsync(
        string usuarioId,
        DateOnly inicioSemana,
        DateOnly hoje,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concurso = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => new
            {
                c.Id,
                c.Nome,
                c.CargoOrgao,
                c.Banca,
                c.DataProva,
                TotalMaterias = c.Materias.Count(),
                TotalTopicos = c.Materias.SelectMany(m => m.Topicos).Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (concurso is null)
        {
            return null;
        }

        var preferencia = await context.PreferenciasEstudo
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancellationToken);

        var totais = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TempoSemanaMinutos = g.Sum(s => s.DataSessao >= inicioSemana && s.DataSessao <= hoje ? s.DuracaoMinutos : 0),
                QuestoesFeitasTotal = g.Sum(s => s.QuestoesFeitas ?? 0),
                QuestoesAcertadasTotal = g.Sum(s => s.QuestoesAcertadas ?? 0)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var datasDistintas = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id && s.DataSessao <= hoje)
            .Select(s => s.DataSessao)
            .Distinct()
            .OrderByDescending(d => d)
            .ToListAsync(cancellationToken);

        return new DadosResumoInicialBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            concurso.Banca,
            concurso.DataProva,
            concurso.TotalMaterias,
            concurso.TotalTopicos,
            preferencia,
            totais?.TempoSemanaMinutos ?? 0,
            totais?.QuestoesFeitasTotal ?? 0,
            totais?.QuestoesAcertadasTotal ?? 0,
            datasDistintas);
    }
}
