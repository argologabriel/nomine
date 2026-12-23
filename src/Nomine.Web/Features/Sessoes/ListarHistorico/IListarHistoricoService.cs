namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public interface IListarHistoricoService
{
    Task<ListarHistoricoResponse> ObterHistoricoAsync(
        ListarHistoricoRequest request,
        CancellationToken cancellationToken = default);

    Task EditarSessaoAsync(
        EditarSessaoRequest request,
        CancellationToken cancellationToken = default);

    Task ExcluirSessaoAsync(
        int sessaoId,
        CancellationToken cancellationToken = default);
}
