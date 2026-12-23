using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public sealed record AgregadoMateriaBruto(
    int MateriaId,
    string Sigla,
    string Nome,
    int QuestoesFeitas,
    int QuestoesAcertadas);

public sealed record DadosPainelDesempenhoBrutos(
    int ConcursoId,
    string NomeConcurso,
    string CargoOrgao,
    PreferenciaEstudo? Preferencia,
    int TotalSessoesNoConcurso,
    IReadOnlyList<AgregadoDiarioBruto> AgregadosDiarios,
    IReadOnlyList<AgregadoMateriaBruto> AgregadosMateriasPeriodoAtual);

public interface IPainelDesempenhoRepository
{
    Task<DadosPainelDesempenhoBrutos?> ObterDadosPainelAtivoAsync(
        string usuarioId,
        DateOnly? dataInicioConsultaDiaria,
        DateOnly? dataFimConsultaDiaria,
        DateOnly? dataInicioMaterias,
        DateOnly? dataFimMaterias,
        CancellationToken cancellationToken = default);
}
