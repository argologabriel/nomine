using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public sealed class GerenciarCicloRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IGerenciarCicloRepository
{
    public async Task<DadosCicloBrutos?> ObterDadosCicloAtivoAsync(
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
            .Select(m => new MateriaCicloBruta(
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

        IReadOnlyList<BlocoCicloBruto> blocos = [];
        if (ciclo is not null)
        {
            blocos = await context.BlocosCiclo
                .AsNoTracking()
                .Where(b => b.CicloEstudoId == ciclo.Id)
                .OrderBy(b => b.Ordem)
                .ThenBy(b => b.Id)
                .Select(b => new BlocoCicloBruto(b.Id, b.MateriaId, b.DuracaoMinutos, b.Ordem))
                .ToListAsync(cancellationToken);
        }

        return new DadosCicloBrutos(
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

    public async Task<bool> ReordenarBlocosAsync(
        string usuarioId,
        IReadOnlyList<int> blocosIdsOrdenados,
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
            .Where(b => b.CicloEstudoId == ciclo.Id)
            .ToListAsync(cancellationToken);

        if (blocos.Count == 0 || blocos.Count != blocosIdsOrdenados.Count)
        {
            return false;
        }

        var mapaBlocos = blocos.ToDictionary(b => b.Id);
        var vistos = new HashSet<int>();

        for (var i = 0; i < blocosIdsOrdenados.Count; i++)
        {
            var id = blocosIdsOrdenados[i];
            if (!vistos.Add(id) || !mapaBlocos.TryGetValue(id, out var bloco))
            {
                return false;
            }

            bloco.Ordem = i + 1;
        }

        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AtualizarDuracaoBlocoAsync(
        string usuarioId,
        int blocoId,
        int duracaoMinutos,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var bloco = await context.BlocosCiclo
            .Include(b => b.CicloEstudo)
            .FirstOrDefaultAsync(
                b => b.Id == blocoId
                    && b.CicloEstudo.Concurso.UsuarioId == usuarioId
                    && b.CicloEstudo.Concurso.Ativo,
                cancellationToken);

        if (bloco is null)
        {
            return false;
        }

        bloco.DuracaoMinutos = duracaoMinutos;
        bloco.CicloEstudo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AtualizarPesoMateriaAsync(
        string usuarioId,
        int materiaId,
        int peso,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var materia = await context.Materias
            .FirstOrDefaultAsync(
                m => m.Id == materiaId
                    && m.Concurso.UsuarioId == usuarioId
                    && m.Concurso.Ativo,
                cancellationToken);

        if (materia is null)
        {
            return false;
        }

        materia.Peso = peso;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AlternarPausaMateriaAsync(
        string usuarioId,
        int materiaId,
        bool pausada,
        int duracaoInicialSeSemBlocos,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var materia = await context.Materias
            .FirstOrDefaultAsync(
                m => m.Id == materiaId
                    && m.Concurso.UsuarioId == usuarioId
                    && m.Concurso.Ativo,
                cancellationToken);

        if (materia is null)
        {
            return false;
        }

        materia.PausadaNoCiclo = pausada;

        var ciclo = await context.CiclosEstudo
            .FirstOrDefaultAsync(c => c.ConcursoId == materia.ConcursoId, cancellationToken);

        if (ciclo is not null)
        {
            var blocos = await context.BlocosCiclo
                .Include(b => b.Materia)
                .Where(b => b.CicloEstudoId == ciclo.Id)
                .OrderBy(b => b.Ordem)
                .ThenBy(b => b.Id)
                .ToListAsync(cancellationToken);

            if (!pausada && blocos.All(b => b.MateriaId != materiaId))
            {
                var proximaOrdem = blocos.Count > 0 ? blocos.Max(b => b.Ordem) + 1 : 1;
                var novoBloco = new BlocoCiclo
                {
                    CicloEstudoId = ciclo.Id,
                    MateriaId = materiaId,
                    DuracaoMinutos = duracaoInicialSeSemBlocos,
                    Ordem = proximaOrdem,
                    Materia = materia
                };

                context.BlocosCiclo.Add(novoBloco);
                await context.SaveChangesAsync(cancellationToken);
                blocos.Add(novoBloco);
            }

            ciclo.BlocoAtualId = ResolverBlocoAtualAposPausa(blocos, ciclo.BlocoAtualId);
            ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RegerarCicloAsync(
        string usuarioId,
        int concursoId,
        IReadOnlyList<BlocoGerado> novosBlocos,
        CancellationToken cancellationToken = default)
    {
        if (novosBlocos.Count == 0)
        {
            return false;
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var concursoValido = await context.Concursos
            .AsNoTracking()
            .AnyAsync(
                c => c.Id == concursoId && c.UsuarioId == usuarioId && c.Ativo,
                cancellationToken);

        if (!concursoValido)
        {
            return false;
        }

        var ciclo = await context.CiclosEstudo
            .FirstOrDefaultAsync(c => c.ConcursoId == concursoId, cancellationToken);

        if (ciclo is null)
        {
            ciclo = new CicloEstudo
            {
                ConcursoId = concursoId,
                NumeroVolta = 1,
                AtualizadoEmUtc = DateTime.UtcNow
            };
            context.CiclosEstudo.Add(ciclo);
            await context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            await context.BlocosCiclo
                .Where(b => b.CicloEstudoId == ciclo.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var entidadesBlocos = novosBlocos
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
        ciclo.NumeroVolta = 1;
        ciclo.AtualizadoEmUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static int? ResolverBlocoAtualAposPausa(
        List<BlocoCiclo> blocosOrdenados,
        int? blocoAtualId)
    {
        if (blocosOrdenados.Count == 0)
        {
            return null;
        }

        var indiceAtual = blocoAtualId.HasValue
            ? blocosOrdenados.FindIndex(b => b.Id == blocoAtualId.Value)
            : -1;

        if (indiceAtual >= 0 && !blocosOrdenados[indiceAtual].Materia.PausadaNoCiclo)
        {
            return blocosOrdenados[indiceAtual].Id;
        }

        if (indiceAtual >= 0)
        {
            for (var deslocamento = 1; deslocamento < blocosOrdenados.Count; deslocamento++)
            {
                var candidato = blocosOrdenados[(indiceAtual + deslocamento) % blocosOrdenados.Count];
                if (!candidato.Materia.PausadaNoCiclo)
                {
                    return candidato.Id;
                }
            }
        }

        var primeiroAtivo = blocosOrdenados.FirstOrDefault(b => !b.Materia.PausadaNoCiclo);
        return primeiroAtivo?.Id;
    }
}
