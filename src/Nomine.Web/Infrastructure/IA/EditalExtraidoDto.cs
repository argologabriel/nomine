namespace Nomine.Web.Infrastructure.IA;

public sealed record EditalExtraidoDto(
    string? NomeConcursoSugerido,
    string? CargoOrgaoSugerido,
    string? BancaSugerida,
    IReadOnlyList<MateriaExtraidaDto> Materias);

public sealed record MateriaExtraidaDto(
    string Nome,
    string Sigla,
    int Peso,
    IReadOnlyList<TopicoExtraidoDto> Topicos);

public sealed record TopicoExtraidoDto(
    string Titulo,
    IReadOnlyList<string> Subtopicos);
