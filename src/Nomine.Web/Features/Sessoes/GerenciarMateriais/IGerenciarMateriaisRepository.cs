using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public sealed record MaterialEdicaoInfo(
    int Id,
    int TopicoId,
    TipoMaterialEstudo Tipo,
    int MaiorPaginaRegistrada);

public interface IGerenciarMateriaisRepository
{
    Task<(bool Encontrado, bool PossuiSubtopicos)> ObterInfoTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaterialProgressoBruto>> ListarMateriaisPorTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResumoSessoesMaterialBruto>> ObterResumoSessoesPorMateriaisAsync(
        string usuarioId,
        IReadOnlyCollection<int> materiaisIds,
        CancellationToken cancellationToken = default);

    Task<MaterialEdicaoInfo?> ObterInfoMaterialParaEdicaoAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default);

    Task<int> CriarMaterialAsync(
        int topicoId,
        TipoMaterialEstudo tipo,
        string nome,
        int totalUnidades,
        string? urlExterna,
        CancellationToken cancellationToken = default);

    Task<bool> EditarMaterialAsync(
        string usuarioId,
        int materialId,
        string nome,
        int totalUnidades,
        string? urlExterna,
        CancellationToken cancellationToken = default);

    Task<bool> ExcluirMaterialAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default);
}
