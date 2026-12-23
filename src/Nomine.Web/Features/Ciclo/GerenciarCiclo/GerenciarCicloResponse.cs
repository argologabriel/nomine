namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public sealed record BlocoCicloItemResponse(
    int Id,
    int MateriaId,
    string NomeMateria,
    string SiglaMateria,
    int PesoMateria,
    bool MateriaPausada,
    int DuracaoMinutos,
    int Ordem,
    bool EhBlocoAtual);

public sealed record MateriaCicloResumoResponse(
    int Id,
    string Nome,
    string Sigla,
    int Peso,
    bool PausadaNoCiclo,
    int QuantidadeBlocos,
    int TotalMinutosNoCiclo);

public sealed record CicloEstudoResponse(
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    decimal HorasSemanaisConfiguradas,
    bool PossuiConcursoAtivo,
    bool PossuiMaterias,
    bool PossuiDisponibilidadeConfigurada,
    bool PossuiCicloGerado,
    int? BlocoAtualId,
    int NumeroVolta,
    int TotalMinutosAtivos,
    int TotalBlocosAtivos,
    IReadOnlyList<BlocoCicloItemResponse> Blocos,
    IReadOnlyList<MateriaCicloResumoResponse> Materias);
