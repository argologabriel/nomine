using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Sessoes;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public sealed class RotacaoGuiadaRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IRotacaoGuiadaRepository
{
    public async Task<DadosRotacaoBrutos?> ObterDadosRotacaoAtivaAsync(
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

        var preferencia = await context.PreferenciasEstudo
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancellationToken);

        var materias = await context.Materias
            .AsNoTracking()
            .Where(m => m.ConcursoId == concurso.Id)
            .OrderBy(m => m.Ordem)
            .ThenBy(m => m.Id)
            .Select(m => new MateriaRotacaoBruta(
                m.Id,
                m.Nome,
                m.Sigla,
                m.Peso,
                m.Ordem,
                m.PausadaNoCiclo))
            .ToListAsync(cancellationToken);

        var ciclo = await context.CiclosEstudo
            .AsNoTracking()
            .Where(c => c.ConcursoId == concurso.Id)
            .Select(c => new { c.Id, c.BlocoAtualId, c.NumeroVolta })
            .FirstOrDefaultAsync(cancellationToken);

        IReadOnlyList<BlocoRotacaoBruto> blocos = [];
        if (ciclo is not null)
        {
            blocos = await context.BlocosCiclo
                .AsNoTracking()
                .Where(b => b.CicloEstudoId == ciclo.Id)
                .OrderBy(b => b.Ordem)
                .ThenBy(b => b.Id)
                .Select(b => new BlocoRotacaoBruto(b.Id, b.MateriaId, b.DuracaoMinutos, b.Ordem))
                .ToListAsync(cancellationToken);
        }

        return new DadosRotacaoBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            preferencia,
            ciclo?.Id,
            ciclo?.BlocoAtualId,
            ciclo?.NumeroVolta ?? 1,
            materias,
            blocos);
    }

    public async Task CriarCicloInicialAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<BlocoGerado> blocos,
        CancellationToken cancellationToken = default)
    {
        if (blocos.Count == 0)
        {
            return;
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var concursoValido = await context.Concursos
            .AsNoTracking()
            .AnyAsync(c => c.Id == concursoId && c.UsuarioId == usuarioId, cancellationToken);

        if (!concursoValido)
        {
            return;
        }

        var jaExiste = await context.CiclosEstudo
            .AsNoTracking()
            .AnyAsync(c => c.ConcursoId == concursoId, cancellationToken);

        if (jaExiste)
        {
            return;
        }

        var ciclo = new CicloEstudo
        {
            ConcursoId = concursoId,
            NumeroVolta = 1,
            AtualizadoEmUtc = DateTime.UtcNow
        };

        context.CiclosEstudo.Add(ciclo);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        var entidadesBlocos = blocos
            .Select(b => new BlocoCiclo
            {
                CicloEstudoId = ciclo.Id,
                MateriaId = b.MateriaId,
                DuracaoMinutos = b.DuracaoMinutos,
                Ordem = b.Ordem
            })
            .ToList();

        context.BlocosCiclo.AddRange(entidadesBlocos);
        await context.SaveChangesAsync(cancellationToken);

        ciclo.BlocoAtualId = entidadesBlocos[0].Id;
        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AnexarBlocosNovasMateriasAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<(int MateriaId, int DuracaoMinutos)> novosBlocos,
        CancellationToken cancellationToken = default)
    {
        if (novosBlocos.Count == 0)
        {
            return;
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var ciclo = await context.CiclosEstudo
            .FirstOrDefaultAsync(
                c => c.ConcursoId == concursoId && c.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (ciclo is null)
        {
            return;
        }

        var blocosExistentes = await context.BlocosCiclo
            .AsNoTracking()
            .Where(b => b.CicloEstudoId == ciclo.Id)
            .Select(b => new { b.MateriaId, b.Ordem })
            .ToListAsync(cancellationToken);

        var materiasPresentes = blocosExistentes.Select(b => b.MateriaId).ToHashSet();
        var proximaOrdem = blocosExistentes.Count > 0
            ? blocosExistentes.Max(b => b.Ordem) + 1
            : 1;

        var entidadesNovas = new List<BlocoCiclo>();
        foreach (var (materiaId, duracao) in novosBlocos)
        {
            if (materiasPresentes.Add(materiaId))
            {
                entidadesNovas.Add(new BlocoCiclo
                {
                    CicloEstudoId = ciclo.Id,
                    MateriaId = materiaId,
                    DuracaoMinutos = duracao,
                    Ordem = proximaOrdem++
                });
            }
        }

        if (entidadesNovas.Count == 0)
        {
            return;
        }

        context.BlocosCiclo.AddRange(entidadesNovas);
        await context.SaveChangesAsync(cancellationToken);

        if (!ciclo.BlocoAtualId.HasValue)
        {
            ciclo.BlocoAtualId = entidadesNovas[0].Id;
        }

        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task AtualizarBlocoAtualAsync(
        string usuarioId,
        int concursoId,
        int? blocoAtualId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var ciclo = await context.CiclosEstudo
            .FirstOrDefaultAsync(
                c => c.ConcursoId == concursoId && c.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (ciclo is null)
        {
            return;
        }

        ciclo.BlocoAtualId = blocoAtualId;
        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TopicoRotacaoBruto>> ObterTopicosMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Topicos
            .AsNoTracking()
            .Where(t => t.MateriaId == materiaId && t.Materia.Concurso.UsuarioId == usuarioId)
            .OrderBy(t => t.Ordem)
            .ThenBy(t => t.Id)
            .Select(t => new TopicoRotacaoBruto(t.Id, t.TopicoPaiId, t.Titulo, t.Ordem))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<MaterialProgressoBruto> Materiais, IReadOnlyList<ResumoSessoesMaterialBruto> Resumos)> ObterMateriaisEResumosMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var materiais = await context.MateriaisEstudo
            .AsNoTracking()
            .Where(m => m.Topico.MateriaId == materiaId && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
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

        if (materiais.Count == 0)
        {
            return ([], []);
        }

        var materiaisIds = materiais.Select(m => m.Id).ToList();
        var resumos = await context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.MaterialEstudoId.HasValue
                && materiaisIds.Contains(s.MaterialEstudoId.Value)
                && s.Concurso.UsuarioId == usuarioId)
            .GroupBy(s => s.MaterialEstudoId!.Value)
            .Select(g => new ResumoSessoesMaterialBruto(
                g.Key,
                g.Sum(s => s.DuracaoMinutos),
                g.Max(s => s.PaginaFinal),
                g.Sum(s => s.QuestoesFeitas ?? 0),
                g.Sum(s => s.QuestoesAcertadas ?? 0)))
            .ToListAsync(cancellationToken);

        return (materiais, resumos);
    }

    public async Task<bool> AvancarBlocoAsync(
        string usuarioId,
        int blocoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var ciclo = await context.CiclosEstudo
            .FirstOrDefaultAsync(
                c => c.Concurso.UsuarioId == usuarioId && c.Concurso.Ativo,
                cancellationToken);

        if (ciclo is null)
        {
            return false;
        }

        var blocos = await context.BlocosCiclo
            .AsNoTracking()
            .Where(b => b.CicloEstudoId == ciclo.Id)
            .OrderBy(b => b.Ordem)
            .ThenBy(b => b.Id)
            .Select(b => new { b.Id, b.Materia.PausadaNoCiclo })
            .ToListAsync(cancellationToken);

        var indiceAtual = blocos.FindIndex(b => b.Id == blocoId);
        if (indiceAtual < 0)
        {
            return false;
        }

        var possuiAtivos = blocos.Any(b => !b.PausadaNoCiclo);
        if (!possuiAtivos)
        {
            return false;
        }

        int? proximoBlocoId = null;
        var completouVolta = false;

        for (var i = indiceAtual + 1; i < blocos.Count; i++)
        {
            if (!blocos[i].PausadaNoCiclo)
            {
                proximoBlocoId = blocos[i].Id;
                break;
            }
        }

        if (!proximoBlocoId.HasValue)
        {
            completouVolta = true;
            for (var i = 0; i <= indiceAtual; i++)
            {
                if (!blocos[i].PausadaNoCiclo)
                {
                    proximoBlocoId = blocos[i].Id;
                    break;
                }
            }
        }

        ciclo.BlocoAtualId = proximoBlocoId;
        if (completouVolta)
        {
            ciclo.NumeroVolta = Math.Max(1, ciclo.NumeroVolta) + 1;
        }

        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
