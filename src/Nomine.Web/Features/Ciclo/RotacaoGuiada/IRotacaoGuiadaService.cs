namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public interface IRotacaoGuiadaService
{
    Task<RotacaoGuiadaResponse> ObterRotacaoAtualAsync(
        CancellationToken cancellationToken = default);

    Task<RotacaoGuiadaResponse> AvancarBlocoAsync(
        AvancarBlocoCicloRequest request,
        CancellationToken cancellationToken = default);
}
