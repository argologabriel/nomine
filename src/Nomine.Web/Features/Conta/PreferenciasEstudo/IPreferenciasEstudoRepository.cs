using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public interface IPreferenciasEstudoRepository
{
    Task<PreferenciaEstudo?> ObterPorUsuarioIdAsync(string usuarioId, CancellationToken cancellationToken = default);
    Task<PreferenciaEstudo> SalvarAsync(PreferenciaEstudo preferencia, CancellationToken cancellationToken = default);
}
