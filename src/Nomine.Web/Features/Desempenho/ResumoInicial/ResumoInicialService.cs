using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Ciclo;
using Nomine.Web.Features.Sessoes;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Desempenho.ResumoInicial;

public sealed class ResumoInicialService(
    IResumoInicialRepository repository,
    IUsuarioAtualService usuarioAtualService) : IResumoInicialService
{
    public async Task<ResumoInicialResponse> ObterResumoAtivoAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var inicioSemana = CalculadorDesempenho.CalcularInicioSemanaAtual(hoje);

        var brutos = await repository.ObterDadosResumoAtivoAsync(
            usuarioId,
            inicioSemana,
            hoje,
            cancellationToken);

        if (brutos is null)
        {
            return new ResumoInicialResponse(
                PossuiConcursoAtivo: false,
                ConcursoId: null,
                NomeConcurso: null,
                CargoOrgao: null,
                Banca: null,
                DataProva: null,
                TotalMaterias: 0,
                TotalTopicos: 0,
                SituacaoProva: SituacaoDataProva.NaoDefinida,
                DiasParaProva: null,
                TempoSemanaMinutos: 0,
                MetaSemanalHoras: 0m,
                PercentualMetaSemanal: 0m,
                QuestoesFeitasTotal: 0,
                QuestoesAcertadasTotal: 0,
                TaxaAcertoGeral: null,
                MetaTaxaAcerto: PreferenciaEstudo.MetaTaxaAcertoInicial,
                SequenciaDiasConsecutivos: 0,
                EstudouHoje: false);
        }

        var (situacaoProva, diasParaProva) = AvaliarDataProva(brutos.DataProva, hoje);
        var metaTaxaAcerto = brutos.Preferencia?.MetaTaxaAcerto ?? PreferenciaEstudo.MetaTaxaAcertoInicial;
        var metaSemanalHoras = GeradorCicloEstudos.CalcularHorasSemanaisEfetivas(brutos.Preferencia);

        var percentualMetaSemanal = metaSemanalHoras > 0m
            ? Math.Min(
                100m,
                Math.Round((brutos.TempoSemanaMinutos / 60m) * 100m / metaSemanalHoras, 1, MidpointRounding.AwayFromZero))
            : 0m;

        decimal? taxaAcertoGeral = brutos.QuestoesFeitasTotal > 0
            ? CalculadorMetricasEstudo.CalcularTaxaAcerto(
                brutos.QuestoesFeitasTotal,
                brutos.QuestoesAcertadasTotal)
            : null;

        var (sequencia, estudouHoje) = CalculadorDesempenho.CalcularSequenciaDias(
            brutos.DatasDistintasDescendentes,
            hoje);

        return new ResumoInicialResponse(
            PossuiConcursoAtivo: true,
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            brutos.Banca,
            brutos.DataProva,
            brutos.TotalMaterias,
            brutos.TotalTopicos,
            situacaoProva,
            diasParaProva,
            brutos.TempoSemanaMinutos,
            metaSemanalHoras,
            percentualMetaSemanal,
            brutos.QuestoesFeitasTotal,
            brutos.QuestoesAcertadasTotal,
            taxaAcertoGeral,
            metaTaxaAcerto,
            sequencia,
            estudouHoje);
    }

    private static (SituacaoDataProva Situacao, int? Dias) AvaliarDataProva(DateOnly? dataProva, DateOnly hoje)
    {
        if (!dataProva.HasValue)
        {
            return (SituacaoDataProva.NaoDefinida, null);
        }

        var diferenca = dataProva.Value.DayNumber - hoje.DayNumber;
        if (diferenca > 0)
        {
            return (SituacaoDataProva.Futura, diferenca);
        }

        if (diferenca == 0)
        {
            return (SituacaoDataProva.Hoje, 0);
        }

        return (SituacaoDataProva.Encerrada, diferenca);
    }
}
