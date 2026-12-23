using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public sealed record FiltroHistoricoConsulta(
    int? MateriaId,
    TipoAtividadeEstudo? TipoAtividade,
    DateOnly? DataInicial,
    DateOnly? DataFinal,
    string? TermoBusca,
    OrdenacaoHistorico Ordenacao,
    int Pagina,
    int TamanhoPagina);

public sealed record ItemHistoricoBruto(
    int Id,
    DateOnly DataSessao,
    int MateriaId,
    string SiglaMateria,
    string NomeMateria,
    int TopicoId,
    string? TopicoPaiTitulo,
    string TopicoTitulo,
    int? MaterialEstudoId,
    string? NomeMaterial,
    TipoMaterialEstudo? TipoMaterial,
    TipoAtividadeEstudo TipoAtividade,
    int DuracaoMinutos,
    int? PaginaInicial,
    int? PaginaFinal,
    int? QuestoesFeitas,
    int? QuestoesAcertadas);

public sealed record DadosHistoricoBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    int TotalSessoesNoConcurso,
    int TotalRegistrosFiltrados,
    int TempoTotalMinutosFiltrados,
    int QuestoesFeitasFiltradas,
    int QuestoesAcertadasFiltradas,
    int PaginaAtual,
    int TamanhoPagina,
    int TotalPaginas,
    IReadOnlyList<ItemHistoricoBruto> Itens,
    IReadOnlyList<MateriaFiltroHistoricoResponse> MateriasFiltro);

public sealed record ContextoEdicaoSessao(
    int? ConcursoAtivoId,
    bool SessaoEncontrada,
    bool TopicoEncontrado,
    bool TopicoPossuiSubtopicos,
    MaterialProgressoBruto? Material);

public interface IListarHistoricoRepository
{
    Task<DadosHistoricoBrutos?> ObterHistoricoAsync(
        string usuarioId,
        FiltroHistoricoConsulta filtro,
        CancellationToken cancellationToken = default);

    Task<ContextoEdicaoSessao> ObterContextoEdicaoAsync(
        string usuarioId,
        int sessaoId,
        int topicoId,
        int? materialEstudoId,
        CancellationToken cancellationToken = default);

    Task<bool> AtualizarSessaoAsync(
        string usuarioId,
        int sessaoId,
        int topicoId,
        int? materialEstudoId,
        DadosSessaoValidados dados,
        CancellationToken cancellationToken = default);

    Task<bool> ExcluirSessaoAsync(
        string usuarioId,
        int sessaoId,
        CancellationToken cancellationToken = default);
}
