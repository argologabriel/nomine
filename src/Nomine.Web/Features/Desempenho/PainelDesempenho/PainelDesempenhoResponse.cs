namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public enum DirecaoVariacao
{
    Neutra = 0,
    Positiva = 1,
    Negativa = 2
}

public sealed record VariacaoIndicadorResponse(
    DirecaoVariacao Direcao,
    string Texto);

public sealed record IndicadoresDesempenhoResponse(
    int QuestoesFeitas,
    int QuestoesAcertadas,
    decimal? TaxaAcertoPercentual,
    int TempoEstudadoMinutos,
    decimal HorasPorDia,
    decimal QuestoesPorDia,
    int DiasNoPeriodo,
    bool PossuiComparacao,
    VariacaoIndicadorResponse? VariacaoQuestoes,
    VariacaoIndicadorResponse? VariacaoTaxaAcerto,
    VariacaoIndicadorResponse? VariacaoTempo,
    VariacaoIndicadorResponse? VariacaoRitmoHoras)
{
    public static IndicadoresDesempenhoResponse Zerado =>
        new(0, 0, null, 0, 0m, 0m, 1, false, null, null, null, null);
}

public sealed record PontoVolumeDiarioResponse(
    string Rotulo,
    int TempoMinutos,
    int QuestoesFeitas);

public sealed record AcertoMateriaResponse(
    int MateriaId,
    string Sigla,
    string Nome,
    int QuestoesFeitas,
    int QuestoesAcertadas,
    decimal TaxaAcertoPercentual,
    bool AcimaDaMeta);

public sealed record PontoEvolucaoAcertoResponse(
    string Rotulo,
    int QuestoesFeitas,
    int QuestoesAcertadas,
    decimal TaxaAcertoPercentual);

public sealed record PainelDesempenhoResponse(
    bool PossuiConcursoAtivo,
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    int TotalSessoesNoConcurso,
    bool PossuiSessoesNoPeriodo,
    PeriodoDesempenho Periodo,
    DateOnly? DataInicioPeriodo,
    DateOnly? DataFimPeriodo,
    decimal MetaTaxaAcerto,
    IndicadoresDesempenhoResponse Indicadores,
    IReadOnlyList<PontoVolumeDiarioResponse> PontosVolumeDiario,
    bool AgrupadoPorSemana,
    IReadOnlyList<AcertoMateriaResponse> AcertoPorMateria,
    IReadOnlyList<PontoEvolucaoAcertoResponse> PontosEvolucaoAcerto);
