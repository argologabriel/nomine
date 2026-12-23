namespace Nomine.Web.Data.Entities;

public sealed class Materia
{
    public int Id { get; set; }
    public int ConcursoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Sigla { get; set; } = string.Empty;
    public int Peso { get; set; } = 3;
    public int Ordem { get; set; }
    public bool PausadaNoCiclo { get; set; }

    public Concurso Concurso { get; set; } = null!;
    public ICollection<Topico> Topicos { get; set; } = [];
    public ICollection<BlocoCiclo> BlocosCiclo { get; set; } = [];
}
