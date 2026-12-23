namespace Nomine.Web.Features.Concursos.ListarConcursos;

public sealed record ConcursoResumoResponse(
    int Id,
    string Nome,
    string CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    bool Ativo,
    int TotalMaterias,
    int TotalTopicos,
    DateTime CriadoEmUtc);

public sealed record ConcursoAtivoResponse(
    int Id,
    string Nome,
    string CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    int TotalMaterias,
    int TotalTopicos);
