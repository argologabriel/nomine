namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public interface IEditalVerticalizadoRepository
{
    Task<EditalDadosBrutos?> ObterDadosEditalAtivoAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<int?> CriarMateriaNoConcursoAtivoAsync(
        string usuarioId,
        string nome,
        string sigla,
        int peso,
        CancellationToken cancellationToken = default);

    Task<bool> EditarMateriaAsync(
        string usuarioId,
        int materiaId,
        string nome,
        string sigla,
        int peso,
        CancellationToken cancellationToken = default);

    Task<bool> ExcluirMateriaAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default);

    Task<bool> MateriaPertenceAoUsuarioAsync(
        string usuarioId,
        int materiaId,
        CancellationToken cancellationToken = default);

    Task<(bool Encontrado, int? TopicoPaiDoPaiId, bool PossuiMateriaisOuSessoes)> ObterInfoTopicoPaiAsync(
        string usuarioId,
        int materiaId,
        int topicoPaiId,
        CancellationToken cancellationToken = default);

    Task<int> CriarTopicoAsync(
        int materiaId,
        int? topicoPaiId,
        string titulo,
        CancellationToken cancellationToken = default);

    Task<bool> EditarTopicoAsync(
        string usuarioId,
        int topicoId,
        string titulo,
        CancellationToken cancellationToken = default);

    Task<bool> ExcluirTopicoAsync(
        string usuarioId,
        int topicoId,
        CancellationToken cancellationToken = default);
}
