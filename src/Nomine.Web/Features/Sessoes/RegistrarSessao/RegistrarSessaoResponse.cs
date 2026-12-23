using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public sealed record TopicoFolhaOpcaoResponse(
    int Id,
    int MateriaId,
    int? TopicoPaiId,
    string? TopicoPaiTitulo,
    string Titulo,
    string CaminhoExibicao,
    IReadOnlyList<MaterialEstudoResponse> Materiais);

public sealed record MateriaOpcaoRegistroResponse(
    int Id,
    string Nome,
    string Sigla,
    IReadOnlyList<TopicoFolhaOpcaoResponse> TopicosFolha);

public sealed record OpcoesRegistroSessaoResponse(
    bool PossuiConcursoAtivo,
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    IReadOnlyList<MateriaOpcaoRegistroResponse> Materias)
{
    public bool PossuiTopicosFolha => Materias.Any(m => m.TopicosFolha.Count > 0);
}

public sealed record RegistrarSessaoResponse(
    int SessaoId,
    int ConcursoId,
    int TopicoId,
    MaterialEstudoResponse? MaterialAtualizado,
    bool BlocoCicloAvancado,
    string? AvisoCiclo);
