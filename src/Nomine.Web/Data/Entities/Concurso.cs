namespace Nomine.Web.Data.Entities;

public sealed class Concurso
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string CargoOrgao { get; set; } = string.Empty;
    public string? Banca { get; set; }
    public DateOnly? DataProva { get; set; }
    public bool Ativo { get; set; }
    public DateTime CriadoEmUtc { get; set; } = DateTime.UtcNow;
    public DateTime AtualizadoEmUtc { get; set; } = DateTime.UtcNow;

    public Usuario Usuario { get; set; } = null!;
    public ICollection<Materia> Materias { get; set; } = [];
    public CicloEstudo? CicloEstudo { get; set; }
    public ICollection<SessaoEstudo> Sessoes { get; set; } = [];
}
