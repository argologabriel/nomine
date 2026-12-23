namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public interface IPainelDesempenhoService
{
    Task<PainelDesempenhoResponse> ObterPainelAsync(
        PainelDesempenhoRequest request,
        CancellationToken cancellationToken = default);
}
