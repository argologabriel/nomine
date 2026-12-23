using System.ComponentModel.DataAnnotations;

namespace Nomine.Web.Features.Concursos.ListarConcursos;

public sealed class EditarConcursoRequest
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome do concurso.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "O nome do concurso deve ter entre 2 e 150 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o cargo ou órgão.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "O cargo/órgão deve ter entre 2 e 150 caracteres.")]
    public string CargoOrgao { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "A banca deve ter no máximo 100 caracteres.")]
    public string? Banca { get; set; }

    public DateOnly? DataProva { get; set; }
}
