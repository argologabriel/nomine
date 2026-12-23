namespace Nomine.Web.Data.Entities;

public sealed class MaterialEstudo
{
    public int Id { get; set; }
    public int TopicoId { get; set; }
    public TipoMaterialEstudo Tipo { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int TotalUnidades { get; set; }
    public string? UrlExterna { get; set; }
    public int Ordem { get; set; }
    public DateTime CriadoEmUtc { get; set; } = DateTime.UtcNow;
    public DateTime AtualizadoEmUtc { get; set; } = DateTime.UtcNow;

    public Topico Topico { get; set; } = null!;
    public ICollection<SessaoEstudo> Sessoes { get; set; } = [];
}
