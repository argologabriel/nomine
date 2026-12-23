using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Concursos.ListarConcursos;

public sealed class ListarConcursosRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IListarConcursosRepository
{
    public async Task<IReadOnlyList<ConcursoResumoResponse>> ListarPorUsuarioAsync(
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.Ativo)
            .ThenByDescending(c => c.CriadoEmUtc)
            .Select(c => new ConcursoResumoResponse(
                c.Id,
                c.Nome,
                c.CargoOrgao,
                c.Banca,
                c.DataProva,
                c.Ativo,
                c.Materias.Count(),
                c.Materias.SelectMany(m => m.Topicos).Count(),
                c.CriadoEmUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ConcursoAtivoResponse?> ObterAtivoPorUsuarioAsync(
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => new ConcursoAtivoResponse(
                c.Id,
                c.Nome,
                c.CargoOrgao,
                c.Banca,
                c.DataProva,
                c.Materias.Count(),
                c.Materias.SelectMany(m => m.Topicos).Count()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ConcursoResumoResponse> CriarAsync(
        Concurso concurso,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var possuiAtivo = await context.Concursos
            .AnyAsync(c => c.UsuarioId == concurso.UsuarioId && c.Ativo, cancellationToken);

        concurso.Ativo = !possuiAtivo;
        context.Concursos.Add(concurso);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ConcursoResumoResponse(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            concurso.Banca,
            concurso.DataProva,
            concurso.Ativo,
            0,
            0,
            concurso.CriadoEmUtc);
    }

    public async Task<bool> EditarAsync(
        int concursoId,
        string usuarioId,
        string nome,
        string cargoOrgao,
        string? banca,
        DateOnly? dataProva,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concurso = await context.Concursos
            .FirstOrDefaultAsync(c => c.Id == concursoId && c.UsuarioId == usuarioId, cancellationToken);

        if (concurso is null)
        {
            return false;
        }

        concurso.Nome = nome;
        concurso.CargoOrgao = cargoOrgao;
        concurso.Banca = banca;
        concurso.DataProva = dataProva;
        concurso.AtualizadoEmUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DefinirAtivoAsync(
        int concursoId,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var alvo = await context.Concursos
            .FirstOrDefaultAsync(c => c.Id == concursoId && c.UsuarioId == usuarioId, cancellationToken);

        if (alvo is null)
        {
            return false;
        }

        if (alvo.Ativo)
        {
            return true;
        }

        var agora = DateTime.UtcNow;

        await context.Concursos
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Ativo, false)
                      .SetProperty(c => c.AtualizadoEmUtc, agora),
                cancellationToken);

        alvo.Ativo = true;
        alvo.AtualizadoEmUtc = agora;

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<(bool Encontrado, bool EraAtivo)> ExcluirAsync(
        int concursoId,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var concurso = await context.Concursos
            .AsNoTracking()
            .Where(c => c.Id == concursoId && c.UsuarioId == usuarioId)
            .Select(c => new { c.Id, c.Ativo })
            .FirstOrDefaultAsync(cancellationToken);

        if (concurso is null)
        {
            return (false, false);
        }

        await context.BlocosCiclo
            .Where(b => b.CicloEstudo.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.CiclosEstudo
            .Where(c => c.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.SessoesEstudo
            .Where(s => s.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.MateriaisEstudo
            .Where(m => m.Topico.Materia.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.Materia.ConcursoId == concursoId && t.TopicoPaiId != null)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Topicos
            .Where(t => t.Materia.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Materias
            .Where(m => m.ConcursoId == concursoId)
            .ExecuteDeleteAsync(cancellationToken);

        await context.Concursos
            .Where(c => c.Id == concursoId && c.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(cancellationToken);

        if (concurso.Ativo)
        {
            var proximo = await context.Concursos
                .Where(c => c.UsuarioId == usuarioId)
                .OrderByDescending(c => c.CriadoEmUtc)
                .ThenByDescending(c => c.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (proximo is not null)
            {
                proximo.Ativo = true;
                proximo.AtualizadoEmUtc = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return (true, concurso.Ativo);
    }
}
