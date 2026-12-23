namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public interface IRegistrarSessaoService
{
    Task<OpcoesRegistroSessaoResponse> ObterOpcoesAsync(
        CancellationToken cancellationToken = default);

    Task<RegistrarSessaoResponse> RegistrarAsync(
        RegistrarSessaoRequest request,
        CancellationToken cancellationToken = default);
}
