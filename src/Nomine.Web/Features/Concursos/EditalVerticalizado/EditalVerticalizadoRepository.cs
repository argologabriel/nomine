using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Sessoes;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public sealed class EditalVerticalizadoRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IEditalVerticalizadoRepository
{
    public async Task<EditalDadosBrutos?> ObterDadosEditalAtivoAsync(
        string usuarioId,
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
                c.DataProva
            })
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
            .Select(m => new MateriaBruta(m.Id, m.Nome, m.Sigla, m.Peso, m.Ordem))
            .ToListAsync(cancellationToken);

        var topicos = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Materia.ConcursoId == concurso.Id)
            .OrderBy(t => t.Ordem)
            .ThenBy(t => t.Id)
            .Select(t => new TopicoBruto(t.Id, t.MateriaId, t.TopicoPaiId, t.Titulo, t.Ordem))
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

        var resumosSessoes = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id)
            .GroupBy(s => new { s.TopicoId, s.MaterialEstudoId })
            .Select(g => new ResumoSessoesTopicoBruto(
                g.Key.TopicoId,
                g.Key.MaterialEstudoId,
                g.Sum(s => s.DuracaoMinutos),
                g.Max(s => s.PaginaFinal),
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .ToListAsync(cancellationToken);

        return new EditalDadosBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            concurso.Banca,
            concurso.DataProva,
            materias,
            topicos,
            materiais,
            resumosSessoes);
    }

    public async Task<int?> CriarMateriaNoConcursoAtivoAsync(
        string usuarioId,
        string nome,
        string sigla,
        int peso,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concursoId = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!concursoId.HasValue)
        {
            return null;
        }

        var maiorOrdem = await context.Materias
            .Where(m => m.ConcursoId == concursoId.Value)
            .Select(m => (int?)m.Ordem)
            .MaxAsync(cancellationToken) ?? 0;

        var materia = new Materia
        {
            ConcursoId = concursoId.Value,
            Nome = nome,
            Sigla = sigla,
            Peso = peso,
            Ordem = maiorOrdem + 1
        };

        context.Materias.Add(materia);
        await context.SaveChangesAsync(cancellationToken);
        return materia.Id;
    }

    public async Task<bool> EditarMateriaAsync(
        string usuarioId,
        int materiaId,
        string nome,
        string sigla,
        int peso,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var materia = await context.Materias
            .FirstOrDefaultAsync(
                m => m.Id == materiaId && m.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (materia is null)
        {
            return false;
        }

        materia.Nome = nome;
        materia.Sigla = sigla;
        materia.Peso = peso;

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExcluirMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var materia = await context.Materias
            .AsNoTracking()
            .Where(m => m.Id == materiaId && m.Concurso.UsuarioId == usuarioId)
            .Select(m => new { m.Id, m.ConcursoId })
            .FirstOrDefaultAsync(cancellationToken);

        if (materia is null)
        {
            return false;
        }

        var blocosRemovidosIds = await context.BlocosCiclo
            .AsNoTracking()
            .Where(b => b.MateriaId == materiaId)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        if (blocosRemovidosIds.Count > 0)
        {
            await context.BlocosCiclo
                .Where(b => b.MateriaId == materiaId)
                .ExecuteDeleteAsync(cancellationToken);

            var ciclo = await context.CiclosEstudo
                .FirstOrDefaultAsync(c => c.ConcursoId == materia.ConcursoId, cancellationToken);

            if (ciclo is not null)
            {
                if (ciclo.BlocoAtualId.HasValue && blocosRemovidosIds.Contains(ciclo.BlocoAtualId.Value))
                {
                    ciclo.BlocoAtualId = null;
                }

                var blocosRestantes = await context.BlocosCiclo
                    .Where(b => b.CicloEstudoId == ciclo.Id)
                    .OrderBy(b => b.Ordem)
                    .ThenBy(b => b.Id)
                    .ToListAsync(cancellationToken);

                for (var i = 0; i < blocosRestantes.Count; i++)
                {
                    blocosRestantes[i].Ordem = i + 1;
                }

                ciclo.AtualizadoEmUtc = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        await context.SessoesEstudo
            .Where(s => s.Topico.MateriaId == materiaId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.MateriaisEstudo
            .Where(m => m.Topico.MateriaId == materiaId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.MateriaId == materiaId && t.TopicoPaiId != null)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.MateriaId == materiaId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Materias
            .Where(m => m.Id == materiaId && m.Concurso.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MateriaPertenceAoUsuarioAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Materias
            .AsNoTracking()
            .AnyAsync(m => m.Id == materiaId && m.Concurso.UsuarioId == usuarioId, cancellationToken);
    }

    public async Task<(bool Encontrado, int? TopicoPaiDoPaiId, bool PossuiMateriaisOuSessoes)> ObterInfoTopicoPaiAsync(
        string usuarioId,
        int materiaId,
        int topicoPaiId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var pai = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Id == topicoPaiId
                && t.MateriaId == materiaId
                && t.Materia.Concurso.UsuarioId == usuarioId)
            .Select(t => new
            {
                t.Id,
                t.TopicoPaiId,
                PossuiMateriaisOuSessoes = t.Materiais.Any() || t.Sessoes.Any()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return pai is null
            ? (false, null, false)
            : (true, pai.TopicoPaiId, pai.PossuiMateriaisOuSessoes);
    }

    public async Task<int> CriarTopicoAsync(
        int materiaId,
        int? topicoPaiId,
        string titulo,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var maiorOrdem = await context.Topicos
            .Where(t => t.MateriaId == materiaId && t.TopicoPaiId == topicoPaiId)
            .Select(t => (int?)t.Ordem)
            .MaxAsync(cancellationToken) ?? 0;

        var topico = new Topico
        {
            MateriaId = materiaId,
            TopicoPaiId = topicoPaiId,
            Titulo = titulo,
            Ordem = maiorOrdem + 1
        };

        context.Topicos.Add(topico);
        await context.SaveChangesAsync(cancellationToken);
        return topico.Id;
    }

    public async Task<bool> EditarTopicoAsync(
        string usuarioId,
        int topicoId,
        string titulo,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var topico = await context.Topicos
            .FirstOrDefaultAsync(
                t => t.Id == topicoId && t.Materia.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (topico is null)
        {
            return false;
        }

        topico.Titulo = titulo;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExcluirTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var existe = await context.Topicos
            .AnyAsync(t => t.Id == topicoId && t.Materia.Concurso.UsuarioId == usuarioId, cancellationToken);

        if (!existe)
        {
            return false;
        }

        await context.SessoesEstudo
            .Where(s => s.TopicoId == topicoId || s.Topico.TopicoPaiId == topicoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.MateriaisEstudo
            .Where(m => m.TopicoId == topicoId || m.Topico.TopicoPaiId == topicoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.TopicoPaiId == topicoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.Id == topicoId && t.Materia.Concurso.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
