using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public sealed class PreferenciasEstudoRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IPreferenciasEstudoRepository
{
    public async Task<PreferenciaEstudo?> ObterPorUsuarioIdAsync(
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.PreferenciasEstudo
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancellationToken);
    }

    public async Task<PreferenciaEstudo> SalvarAsync(
        PreferenciaEstudo preferencia,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var existente = await context.PreferenciasEstudo
            .FirstOrDefaultAsync(p => p.UsuarioId == preferencia.UsuarioId, cancellationToken);

        if (existente is null)
        {
            context.PreferenciasEstudo.Add(preferencia);
            await context.SaveChangesAsync(cancellationToken);
            return preferencia;
        }

        existente.MetaTaxaAcerto = preferencia.MetaTaxaAcerto;
        existente.ModoDisponibilidade = preferencia.ModoDisponibilidade;
        existente.HorasSemanaisTotais = preferencia.HorasSemanaisTotais;
        existente.HorasSegunda = preferencia.HorasSegunda;
        existente.HorasTerca = preferencia.HorasTerca;
        existente.HorasQuarta = preferencia.HorasQuarta;
        existente.HorasQuinta = preferencia.HorasQuinta;
        existente.HorasSexta = preferencia.HorasSexta;
        existente.HorasSabado = preferencia.HorasSabado;
        existente.HorasDomingo = preferencia.HorasDomingo;
        existente.AtualizadoEmUtc = preferencia.AtualizadoEmUtc;

        await context.SaveChangesAsync(cancellationToken);
        return existente;
    }
}
