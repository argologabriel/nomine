namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public interface IPreferenciasEstudoService
{
    Task<PreferenciasEstudoResponse> ObterAsync(CancellationToken cancellationToken = default);
    Task<PreferenciasEstudoResponse> SalvarAsync(
        SalvarPreferenciasEstudoRequest request,
        CancellationToken cancellationToken = default);
}
