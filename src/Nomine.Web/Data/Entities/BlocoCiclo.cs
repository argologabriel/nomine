namespace Nomine.Web.Data.Entities;

public sealed class BlocoCiclo
{
    public int Id { get; set; }
    public int CicloEstudoId { get; set; }
    public int MateriaId { get; set; }
    public int DuracaoMinutos { get; set; }
    public int Ordem { get; set; }

    public CicloEstudo CicloEstudo { get; set; } = null!;
    public Materia Materia { get; set; } = null!;
}
