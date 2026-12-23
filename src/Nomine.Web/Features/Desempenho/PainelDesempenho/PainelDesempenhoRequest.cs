namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public enum PeriodoDesempenho
{
    Hoje = 1,
    Ultimos7Dias = 2,
    Ultimos30Dias = 3,
    TodoPeriodo = 4
}

public sealed class PainelDesempenhoRequest
{
    public PeriodoDesempenho Periodo { get; set; } = PeriodoDesempenho.Ultimos7Dias;
}
