using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed class SalvarEditalImportadoRequest
{
    [Required(ErrorMessage = "Informe o nome do concurso.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "O nome do concurso deve ter entre 2 e 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o cargo ou órgão.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "O cargo/órgão deve ter entre 2 e 150 caracteres.")]
    public string CargoOrgao { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "A banca deve ter no máximo 100 caracteres.")]
    public string? Banca { get; set; }

    public DateOnly? DataProva { get; set; }

    public List<MateriaImportadaRequest> Materias { get; set; } = [];
}

public sealed class MateriaImportadaRequest
{
    [Required(ErrorMessage = "Informe o nome da matéria.")]
    [StringLength(120, ErrorMessage = "O nome da matéria deve ter no máximo 120 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a sigla da matéria.")]
    [StringLength(15, ErrorMessage = "A sigla deve ter no máximo 15 caracteres.")]
    public string Sigla { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "O peso da matéria deve estar entre 1 e 5.")]
    public int Peso { get; set; } = 3;

    public List<TopicoImportadoRequest> Topicos { get; set; } = [];
}

public sealed class TopicoImportadoRequest
{
    [Required(ErrorMessage = "Informe o título do tópico.")]
    [StringLength(200, ErrorMessage = "O título do tópico deve ter no máximo 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    public List<SubtopicoImportadoRequest> Subtopicos { get; set; } = [];
}

public sealed class SubtopicoImportadoRequest
{
    [Required(ErrorMessage = "Informe o título do subtópico.")]
    [StringLength(200, ErrorMessage = "O título do subtópico deve ter no máximo 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;
}
