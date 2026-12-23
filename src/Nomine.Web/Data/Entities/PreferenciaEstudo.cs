namespace Nomine.Web.Data.Entities;

public sealed class PreferenciaEstudo
{
    public const decimal MetaTaxaAcertoInicial = 75.00m;

    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public decimal MetaTaxaAcerto { get; set; } = MetaTaxaAcertoInicial;
    public ModoDisponibilidadeSemanal ModoDisponibilidade { get; set; } = ModoDisponibilidadeSemanal.TotalSemanal;
    public decimal HorasSemanaisTotais { get; set; }
    public decimal HorasSegunda { get; set; }
    public decimal HorasTerca { get; set; }
    public decimal HorasQuarta { get; set; }
    public decimal HorasQuinta { get; set; }
    public decimal HorasSexta { get; set; }
    public decimal HorasSabado { get; set; }
    public decimal HorasDomingo { get; set; }
    public DateTime AtualizadoEmUtc { get; set; } = DateTime.UtcNow;

    public Usuario Usuario { get; set; } = null!;

    public static PreferenciaEstudo CriarPadrao() => new()
    {
        MetaTaxaAcerto = MetaTaxaAcertoInicial,
        ModoDisponibilidade = ModoDisponibilidadeSemanal.TotalSemanal,
        HorasSemanaisTotais = 0m,
        AtualizadoEmUtc = DateTime.UtcNow
    };
}
