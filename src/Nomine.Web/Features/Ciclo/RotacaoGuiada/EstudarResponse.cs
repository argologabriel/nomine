using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public enum MotivoIndisponibilidadeRotacao
{
    Nenhum = 0,
    SemConcursoAtivo = 1,
    SemMaterias = 2,
    SemDisponibilidadeSemanal = 3,
    TodasMateriasPausadas = 4
}

public sealed record BlocoAtualEstudoResponse(
    int BlocoId,
    int MateriaId,
    string NomeMateria,
    string SiglaMateria,
    int PesoMateria,
    int DuracaoMinutos,
    int OrdemNaFila);

public sealed record TopicoSugeridoResponse(
    int Id,
    int? TopicoPaiId,
    string? TopicoPaiTitulo,
    string Titulo,
    string CaminhoExibicao,
    IReadOnlyList<MaterialEstudoResponse> Materiais,
    int? MaterialSugeridoId)
{
    public MaterialEstudoResponse? MaterialSugerido =>
        MaterialSugeridoId.HasValue
            ? Materiais.FirstOrDefault(m => m.Id == MaterialSugeridoId.Value)
            : null;
}

public sealed record ProximoBlocoFilaResponse(
    int BlocoId,
    int MateriaId,
    string NomeMateria,
    string SiglaMateria,
    int DuracaoMinutos,
    int OrdemNaFila,
    int PassosAteExecucao);

public sealed record RotacaoGuiadaResponse(
    bool PossuiConcursoAtivo,
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    bool PossuiCicloDisponivel,
    MotivoIndisponibilidadeRotacao MotivoIndisponibilidade,
    string? MensagemIndisponibilidade,
    int NumeroVolta,
    int PosicaoBlocoAtual,
    int TotalBlocosAtivos,
    BlocoAtualEstudoResponse? BlocoAtual,
    TopicoSugeridoResponse? TopicoSugerido,
    IReadOnlyList<TopicoSugeridoResponse> TopicosFolhaMateria,
    IReadOnlyList<ProximoBlocoFilaResponse> ProximosBlocos);
