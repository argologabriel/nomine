namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public interface IGerenciarMateriaisService
{
    Task<IReadOnlyList<MaterialEstudoResponse>> ListarPorTopicoAsync(
        int topicoId,
        CancellationToken cancellationToken = default);

    Task SalvarMaterialAsync(
        SalvarMaterialRequest request,
        CancellationToken cancellationToken = default);

    Task ExcluirMaterialAsync(
        int materialId,
        CancellationToken cancellationToken = default);
}
