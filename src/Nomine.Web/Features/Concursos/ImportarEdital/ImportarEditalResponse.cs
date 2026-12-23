namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed record EditalRascunhoResponse(
    string? NomeConcursoSugerido,
    string? CargoOrgaoSugerido,
    string? BancaSugerida,
    IReadOnlyList<MateriaRascunhoResponse> Materias);

public sealed record MateriaRascunhoResponse(
    string Nome,
    string Sigla,
    int Peso,
    IReadOnlyList<TopicoRascunhoResponse> Topicos);

public sealed record TopicoRascunhoResponse(
    string Titulo,
    IReadOnlyList<string> Subtopicos);

public sealed record ConcursoImportadoResponse(
    int ConcursoId,
    string Nome,
    int TotalMaterias,
    int TotalTopicos);
