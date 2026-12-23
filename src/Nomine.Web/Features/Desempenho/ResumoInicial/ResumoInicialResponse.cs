namespace Nomine.Web.Features.Desempenho.ResumoInicial;

public enum SituacaoDataProva
{
    NaoDefinida = 0,
    Futura = 1,
    Hoje = 2,
    Encerrada = 3
}

public sealed record ResumoInicialResponse(
    bool PossuiConcursoAtivo,
    int? ConcursoId,
    string? NomeConcurso,
    string? CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    int TotalMaterias,
    int TotalTopicos,
    SituacaoDataProva SituacaoProva,
    int? DiasParaProva,
    int TempoSemanaMinutos,
    decimal MetaSemanalHoras,
    decimal PercentualMetaSemanal,
    int QuestoesFeitasTotal,
    int QuestoesAcertadasTotal,
    decimal? TaxaAcertoGeral,
    decimal MetaTaxaAcerto,
    int SequenciaDiasConsecutivos,
    bool EstudouHoje);
