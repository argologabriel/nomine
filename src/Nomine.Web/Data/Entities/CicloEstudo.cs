namespace Nomine.Web.Data.Entities;

public sealed class CicloEstudo
{
    public int Id { get; set; }
    public int ConcursoId { get; set; }
    public int? BlocoAtualId { get; set; }
    public int NumeroVolta { get; set; } = 1;
    public DateTime AtualizadoEmUtc { get; set; } = DateTime.UtcNow;

    public Concurso Concurso { get; set; } = null!;
    public ICollection<BlocoCiclo> Blocos { get; set; } = [];
}
