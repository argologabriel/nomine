using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;

namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public sealed class PainelDesempenhoRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IPainelDesempenhoRepository
{
    public async Task<DadosPainelDesempenhoBrutos?> ObterDadosPainelAtivoAsync(
        string usuarioId,
        DateOnly? dataInicioConsultaDiaria,
        DateOnly? dataFimConsultaDiaria,
        DateOnly? dataInicioMaterias,
        DateOnly? dataFimMaterias,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concurso = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => new { c.Id, c.Nome, c.CargoOrgao })
            .FirstOrDefaultAsync(cancellationToken);

        if (concurso is null)
        {
            return null;
        }

        var preferencia = await context.PreferenciasEstudo
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancellationToken);

        var totalSessoes = await context.SessoesEstudo
            .AsNoTracking()
            .CountAsync(s => s.ConcursoId == concurso.Id, cancellationToken);

        if (totalSessoes == 0)
        {
            return new DadosPainelDesempenhoBrutos(
                concurso.Id,
                concurso.Nome,
                concurso.CargoOrgao,
                preferencia,
                TotalSessoesNoConcurso: 0,
                AgregadosDiarios: [],
                AgregadosMateriasPeriodoAtual: []);
        }

        var queryDiaria = context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id);

        if (dataInicioConsultaDiaria.HasValue)
        {
            var inicio = dataInicioConsultaDiaria.Value;
            queryDiaria = queryDiaria.Where(s => s.DataSessao >= inicio);
        }

        if (dataFimConsultaDiaria.HasValue)
        {
            var fim = dataFimConsultaDiaria.Value;
            queryDiaria = queryDiaria.Where(s => s.DataSessao <= fim);
        }

        var agregadosDiarios = await queryDiaria
            .GroupBy(s => s.DataSessao)
            .Select(g => new AgregadoDiarioBruto(
                g.Key,
                g.Sum(s => s.DuracaoMinutos),
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .OrderBy(a => a.DataSessao)
            .ToListAsync(cancellationToken);

        var queryMaterias = context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id && s.QuestoesFeitas > 0);

        if (dataInicioMaterias.HasValue)
        {
            var inicio = dataInicioMaterias.Value;
            queryMaterias = queryMaterias.Where(s => s.DataSessao >= inicio);
        }

        if (dataFimMaterias.HasValue)
        {
            var fim = dataFimMaterias.Value;
            queryMaterias = queryMaterias.Where(s => s.DataSessao <= fim);
        }

        var agregadosMaterias = await queryMaterias
            .GroupBy(s => new
            {
                s.Topico.MateriaId,
                s.Topico.Materia.Sigla,
                s.Topico.Materia.Nome
            })
            .Select(g => new AgregadoMateriaBruto(
                g.Key.MateriaId,
                g.Key.Sigla,
                g.Key.Nome,
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .OrderByDescending(m => m.QuestoesFeitas)
            .ThenBy(m => m.Nome)
            .ToListAsync(cancellationToken);

        return new DadosPainelDesempenhoBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            preferencia,
            totalSessoes,
            agregadosDiarios,
            agregadosMaterias);
    }
}
