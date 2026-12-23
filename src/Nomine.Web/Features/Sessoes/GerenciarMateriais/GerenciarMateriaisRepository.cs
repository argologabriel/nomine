using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public sealed class GerenciarMateriaisRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IGerenciarMateriaisRepository
{
    public async Task<(bool Encontrado, bool PossuiSubtopicos)> ObterInfoTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var info = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Id == topicoId && t.Materia.Concurso.UsuarioId == usuarioId)
            .Select(t => new
            {
                t.Id,
                PossuiSubtopicos = t.Subtopicos.Any()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return info is null ? (false, false) : (true, info.PossuiSubtopicos);
    }

    public async Task<IReadOnlyList<MaterialProgressoBruto>> ListarMateriaisPorTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.MateriaisEstudo
            .AsNoTracking()
            .Where(m => m.TopicoId == topicoId && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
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
    }

    public async Task<IReadOnlyList<ResumoSessoesMaterialBruto>> ObterResumoSessoesPorMateriaisAsync(
        string usuarioId,
        IReadOnlyCollection<int> materiaisIds,
        CancellationToken cancellationToken = default)
    {
        if (materiaisIds.Count == 0)
        {
            return [];
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.SessoesEstudo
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
    }

    public async Task<MaterialEdicaoInfo?> ObterInfoMaterialParaEdicaoAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var material = await context.MateriaisEstudo
            .AsNoTracking()
            .Where(m => m.Id == materialId && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
            .Select(m => new
            {
                m.Id,
                m.TopicoId,
                m.Tipo,
                MaiorPagina = m.Sessoes.Max(s => s.PaginaFinal)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (material is null)
        {
            return null;
        }

        return new MaterialEdicaoInfo(
            material.Id,
            material.TopicoId,
            material.Tipo,
            material.MaiorPagina ?? 0);
    }

    public async Task<int> CriarMaterialAsync(
        int topicoId,
        TipoMaterialEstudo tipo,
        string nome,
        int totalUnidades,
        string? urlExterna,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var maiorOrdem = await context.MateriaisEstudo
            .Where(m => m.TopicoId == topicoId)
            .Select(m => (int?)m.Ordem)
            .MaxAsync(cancellationToken) ?? 0;

        var agora = DateTime.UtcNow;
        var entidade = new MaterialEstudo
        {
            TopicoId = topicoId,
            Tipo = tipo,
            Nome = nome,
            TotalUnidades = totalUnidades,
            UrlExterna = urlExterna,
            Ordem = maiorOrdem + 1,
            CriadoEmUtc = agora,
            AtualizadoEmUtc = agora
        };

        context.MateriaisEstudo.Add(entidade);
        await context.SaveChangesAsync(cancellationToken);
        return entidade.Id;
    }

    public async Task<bool> EditarMaterialAsync(
        string usuarioId,
        int materialId,
        string nome,
        int totalUnidades,
        string? urlExterna,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var material = await context.MateriaisEstudo
            .FirstOrDefaultAsync(
                m => m.Id == materialId && m.Topico.Materia.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (material is null)
        {
            return false;
        }

        material.Nome = nome;
        material.TotalUnidades = totalUnidades;
        material.UrlExterna = urlExterna;
        material.AtualizadoEmUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExcluirMaterialAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var existe = await context.MateriaisEstudo
            .AsNoTracking()
            .AnyAsync(
                m => m.Id == materialId && m.Topico.Materia.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (!existe)
        {
            return false;
        }

        await context.SessoesEstudo
            .Where(s => s.MaterialEstudoId == materialId && s.Concurso.UsuarioId == usuarioId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.MaterialEstudoId, (int?)null)
                      .SetProperty(x => x.AtualizadoEmUtc, DateTime.UtcNow),
                cancellationToken);

        await context.MateriaisEstudo
            .Where(m => m.Id == materialId && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
