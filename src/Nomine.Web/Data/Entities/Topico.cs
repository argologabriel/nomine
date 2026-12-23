namespace Nomine.Web.Data.Entities;

public sealed class Topico
{
    public int Id { get; set; }
    public int MateriaId { get; set; }
    public int? TopicoPaiId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public int Ordem { get; set; }

    public Materia Materia { get; set; } = null!;
    public Topico? TopicoPai { get; set; }
    public ICollection<Topico> Subtopicos { get; set; } = [];
    public ICollection<MaterialEstudo> Materiais { get; set; } = [];
    public ICollection<SessaoEstudo> Sessoes { get; set; } = [];
}
