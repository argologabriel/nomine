namespace Nomine.Web.Features.Desempenho.ResumoInicial;

public interface IResumoInicialService
{
    Task<ResumoInicialResponse> ObterResumoAtivoAsync(
        CancellationToken cancellationToken = default);
}
