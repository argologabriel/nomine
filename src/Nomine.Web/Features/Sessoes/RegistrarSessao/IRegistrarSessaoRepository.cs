using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public sealed record MateriaOpcaoBruta(int Id, string Nome, string Sigla, int Ordem);

public sealed record TopicoOpcaoBruto(int Id, int MateriaId, int? TopicoPaiId, string Titulo, int Ordem);

public sealed record DadosOpcoesRegistroBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    IReadOnlyList<MateriaOpcaoBruta> Materias,
    IReadOnlyList<TopicoOpcaoBruto> Topicos,
    IReadOnlyList<MaterialProgressoBruto> Materiais,
    IReadOnlyList<ResumoSessoesMaterialBruto> ResumosMateriais);

public sealed record ContextoValidacaoSessao(
    int? ConcursoAtivoId,
    bool TopicoEncontrado,
    bool TopicoPossuiSubtopicos,
    MaterialProgressoBruto? Material);

public interface IRegistrarSessaoRepository
{
    Task<DadosOpcoesRegistroBrutos?> ObterDadosOpcoesConcursoAtivoAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<ContextoValidacaoSessao> ObterContextoValidacaoAsync(
        string usuarioId,
        int topicoId,
        int? materialEstudoId,
        CancellationToken cancellationToken = default);

    Task<int> CriarSessaoAsync(
        SessaoEstudo sessao,
        CancellationToken cancellationToken = default);

    Task<(MaterialProgressoBruto? Material, ResumoSessoesMaterialBruto? Resumo)> ObterMaterialComResumoAsync(
        string usuarioId,
        int materialId,
        CancellationToken cancellationToken = default);
}
