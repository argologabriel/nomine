namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public interface IEditalVerticalizadoService
{
    Task<EditalVerticalizadoResponse?> ObterEditalAtivoAsync(
        string? termoBusca = null,
        CancellationToken cancellationToken = default);

    Task SalvarMateriaAsync(
        SalvarMateriaRequest request,
        CancellationToken cancellationToken = default);

    Task ExcluirMateriaAsync(
        int materiaId,
        CancellationToken cancellationToken = default);

    Task SalvarTopicoAsync(
        SalvarTopicoRequest request,
        CancellationToken cancellationToken = default);

    Task ExcluirTopicoAsync(
        int topicoId,
        CancellationToken cancellationToken = default);
}
