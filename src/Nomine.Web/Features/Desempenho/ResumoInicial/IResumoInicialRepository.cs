using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Desempenho.ResumoInicial;

public sealed record DadosResumoInicialBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    string? Banca,
    DateOnly? DataProva,
    int TotalMaterias,
    int TotalTopicos,
    PreferenciaEstudo? Preferencia,
    int TempoSemanaMinutos,
    int QuestoesFeitasTotal,
    int QuestoesAcertadasTotal,
    IReadOnlyList<DateOnly> DatasDistintasDescendentes);

public interface IResumoInicialRepository
{
    Task<DadosResumoInicialBrutos?> ObterDadosResumoAtivoAsync(
        string usuarioId,
        DateOnly inicioSemana,
        DateOnly hoje,
        CancellationToken cancellationToken = default);
}
