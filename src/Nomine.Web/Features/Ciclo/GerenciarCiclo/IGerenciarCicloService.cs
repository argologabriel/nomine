namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public interface IGerenciarCicloService
{
    Task<CicloEstudoResponse> ObterCicloAtivoAsync(CancellationToken cancellationToken = default);

    Task<CicloEstudoResponse> ReordenarBlocosAsync(
        ReordenarBlocosCicloRequest request,
        CancellationToken cancellationToken = default);

    Task<CicloEstudoResponse> AtualizarDuracaoBlocoAsync(
        AtualizarDuracaoBlocoRequest request,
        CancellationToken cancellationToken = default);

    Task<CicloEstudoResponse> AtualizarPesoMateriaAsync(
        AtualizarPesoMateriaCicloRequest request,
        CancellationToken cancellationToken = default);

    Task<CicloEstudoResponse> AlternarPausaMateriaAsync(
        AlternarPausaMateriaCicloRequest request,
        CancellationToken cancellationToken = default);

    Task<CicloEstudoResponse> RegerarCicloAsync(CancellationToken cancellationToken = default);
}
