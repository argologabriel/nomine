namespace Nomine.Web.Data.Entities;

public sealed class SessaoEstudo
{
    public int Id { get; set; }
    public int ConcursoId { get; set; }
    public int TopicoId { get; set; }
    public int? MaterialEstudoId { get; set; }
    public TipoAtividadeEstudo TipoAtividade { get; set; }
    public DateOnly DataSessao { get; set; }
    public int DuracaoMinutos { get; set; }
    public int? PaginaInicial { get; set; }
    public int? PaginaFinal { get; set; }
    public int? QuestoesFeitas { get; set; }
    public int? QuestoesAcertadas { get; set; }
    public DateTime CriadoEmUtc { get; set; } = DateTime.UtcNow;
    public DateTime AtualizadoEmUtc { get; set; } = DateTime.UtcNow;

    public Concurso Concurso { get; set; } = null!;
    public Topico Topico { get; set; } = null!;
    public MaterialEstudo? MaterialEstudo { get; set; }
}
