using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public sealed class RegistrarSessaoRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IRegistrarSessaoRepository
{
    public async Task<DadosOpcoesRegistroBrutos?> ObterDadosOpcoesConcursoAtivoAsync(
        string usuarioId,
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

        var materias = await context.Materias
            .AsNoTracking()
            .Where(m => m.ConcursoId == concurso.Id)
            .OrderBy(m => m.Ordem)
            .ThenBy(m => m.Id)
            .Select(m => new MateriaOpcaoBruta(m.Id, m.Nome, m.Sigla, m.Ordem))
            .ToListAsync(cancellationToken);

        var topicos = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Materia.ConcursoId == concurso.Id)
            .OrderBy(t => t.Ordem)
            .ThenBy(t => t.Id)
            .Select(t => new TopicoOpcaoBruto(t.Id, t.MateriaId, t.TopicoPaiId, t.Titulo, t.Ordem))
            .ToListAsync(cancellationToken);

        var materiais = await context.MateriaisEstudo
            .AsNoTracking()
            .Where(m => m.Topico.Materia.ConcursoId == concurso.Id)
            .OrderBy(m => m.Ordem)
            .ThenBy(m => m.Id)
            .Select(m => new MaterialProgressoBruto(
                m.Id,
                m.TopicoId,
                m.Tipo,
                m.Nome,
                m.TotalUnidades,
                m.UrlExterna,
                m.Ordem))
            .ToListAsync(cancellationToken);

        var resumosMateriais = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id && s.MaterialEstudoId.HasValue)
            .GroupBy(s => s.MaterialEstudoId!.Value)
            .Select(g => new ResumoSessoesMaterialBruto(
                g.Key,
                g.Sum(s => s.DuracaoMinutos),
                g.Max(s => s.PaginaFinal),
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .ToListAsync(cancellationToken);

        return new DadosOpcoesRegistroBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            materias,
            topicos,
            materiais,
            resumosMateriais);
    }

    public async Task<ContextoValidacaoSessao> ObterContextoValidacaoAsync(
        string usuarioId,
        int topicoId,
        int? materialEstudoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concursoAtivoId = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!concursoAtivoId.HasValue)
        {
            return new ContextoValidacaoSessao(null, false, false, null);
        }

        var topico = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Id == topicoId
                && t.Materia.ConcursoId == concursoAtivoId.Value
                && t.Materia.Concurso.UsuarioId == usuarioId)
            .Select(t => new
            {
                t.Id,
                PossuiSubtopicos = t.Subtopicos.Any()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (topico is null)
        {
            return new ContextoValidacaoSessao(concursoAtivoId.Value, false, false, null);
        }

        MaterialProgressoBruto? material = null;
        if (materialEstudoId.HasValue)
        {
            material = await context.MateriaisEstudo
                .AsNoTracking()
                .Where(m => m.Id == materialEstudoId.Value
                    && m.TopicoId == topicoId
                    && m.Topico.Materia.ConcursoId == concursoAtivoId.Value
                    && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
                .Select(m => new MaterialProgressoBruto(
                    m.Id,
                    m.TopicoId,
                    m.Tipo,
                    m.Nome,
                    m.TotalUnidades,
                    m.UrlExterna,
                    m.Ordem))
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new ContextoValidacaoSessao(
            concursoAtivoId.Value,
            TopicoEncontrado: true,
            TopicoPossuiSubtopicos: topico.PossuiSubtopicos,
            Material: material);
    }

    public async Task<int> CriarSessaoAsync(
        SessaoEstudo sessao,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        context.SessoesEstudo.Add(sessao);
        await context.SaveChangesAsync(cancellationToken);
        return sessao.Id;
    }

    public async Task<(MaterialProgressoBruto? Material, ResumoSessoesMaterialBruto? Resumo)> ObterMaterialComResumoAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var material = await context.MateriaisEstudo
            .AsNoTracking()
            .Where(m => m.Id == materialId && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
            .Select(m => new MaterialProgressoBruto(
                m.Id,
                m.TopicoId,
                m.Tipo,
                m.Nome,
                m.TotalUnidades,
                m.UrlExterna,
                m.Ordem))
            .FirstOrDefaultAsync(cancellationToken);

        if (material is null)
        {
            return (null, null);
        }

        var resumo = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.MaterialEstudoId == materialId && s.Concurso.UsuarioId == usuarioId)
            .GroupBy(s => s.MaterialEstudoId!.Value)
            .Select(g => new ResumoSessoesMaterialBruto(
                g.Key,
                g.Sum(s => s.DuracaoMinutos),
                g.Max(s => s.PaginaFinal),
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .FirstOrDefaultAsync(cancellationToken);

        return (material, resumo);
    }
}
