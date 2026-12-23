using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Sessoes;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public sealed class PainelDesempenhoService(
    IPainelDesempenhoRepository repository,
    IUsuarioAtualService usuarioAtualService) : IPainelDesempenhoService
{
    public async Task<PainelDesempenhoResponse> ObterPainelAsync(
        PainelDesempenhoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var periodo = Enum.IsDefined(request.Periodo)
            ? request.Periodo
            : PeriodoDesempenho.Ultimos7Dias;

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var janela = CalculadorDesempenho.CalcularJanela(periodo, hoje);

        var inicioConsultaDiaria = janela.PossuiComparacao
            ? janela.DataInicioAnterior
            : janela.DataInicioAtual;

        var brutos = await repository.ObterDadosPainelAtivoAsync(
            usuarioId,
            inicioConsultaDiaria,
            janela.DataFimAtual,
            janela.DataInicioAtual,
            janela.DataFimAtual,
            cancellationToken);

        if (brutos is null)
        {
            return new PainelDesempenhoResponse(
                PossuiConcursoAtivo: false,
                ConcursoId: null,
                NomeConcurso: null,
                CargoOrgao: null,
                TotalSessoesNoConcurso: 0,
                PossuiSessoesNoPeriodo: false,
                periodo,
                janela.DataInicioAtual,
                janela.DataFimAtual,
                PreferenciaEstudo.MetaTaxaAcertoInicial,
                IndicadoresDesempenhoResponse.Zerado,
                [],
                AgrupadoPorSemana: false,
                [],
                []);
        }

        var metaTaxaAcerto = brutos.Preferencia?.MetaTaxaAcerto ?? PreferenciaEstudo.MetaTaxaAcertoInicial;

        var agregadosAtuais = janela.DataInicioAtual.HasValue && janela.DataFimAtual.HasValue
            ? brutos.AgregadosDiarios
                .Where(a => a.DataSessao >= janela.DataInicioAtual.Value && a.DataSessao <= janela.DataFimAtual.Value)
                .ToList()
            : brutos.AgregadosDiarios.ToList();

        var agregadosAnteriores = janela.PossuiComparacao
            && janela.DataInicioAnterior.HasValue
            && janela.DataFimAnterior.HasValue
            ? brutos.AgregadosDiarios
                .Where(a => a.DataSessao >= janela.DataInicioAnterior.Value && a.DataSessao <= janela.DataFimAnterior.Value)
                .ToList()
            : [];

        var possuiSessoesNoPeriodo = agregadosAtuais.Count > 0;

        var tempoAtual = agregadosAtuais.Sum(a => a.TempoMinutos);
        var feitasAtual = agregadosAtuais.Sum(a => a.QuestoesFeitas);
        var acertadasAtual = agregadosAtuais.Sum(a => a.QuestoesAcertadas);
        decimal? taxaAtual = feitasAtual > 0
            ? CalculadorMetricasEstudo.CalcularTaxaAcerto(feitasAtual, acertadasAtual)
            : null;

        var diasNoPeriodo = CalculadorDesempenho.CalcularDiasParaRitmo(janela, agregadosAtuais, hoje);
        var horasPorDiaAtual = Math.Round((tempoAtual / 60m) / diasNoPeriodo, 2, MidpointRounding.AwayFromZero);
        var questoesPorDiaAtual = Math.Round(feitasAtual / (decimal)diasNoPeriodo, 1, MidpointRounding.AwayFromZero);

        VariacaoIndicadorResponse? varQuestoes = null;
        VariacaoIndicadorResponse? varTaxa = null;
        VariacaoIndicadorResponse? varTempo = null;
        VariacaoIndicadorResponse? varRitmoHoras = null;

        if (janela.PossuiComparacao)
        {
            var tempoAnterior = agregadosAnteriores.Sum(a => a.TempoMinutos);
            var feitasAnterior = agregadosAnteriores.Sum(a => a.QuestoesFeitas);
            var acertadasAnterior = agregadosAnteriores.Sum(a => a.QuestoesAcertadas);
            decimal? taxaAnterior = feitasAnterior > 0
                ? CalculadorMetricasEstudo.CalcularTaxaAcerto(feitasAnterior, acertadasAnterior)
                : null;

            var horasPorDiaAnterior = Math.Round((tempoAnterior / 60m) / diasNoPeriodo, 2, MidpointRounding.AwayFromZero);

            varQuestoes = CalculadorDesempenho.CalcularVariacaoVolume(feitasAtual, feitasAnterior);
            varTaxa = CalculadorDesempenho.CalcularVariacaoTaxaAcerto(taxaAtual, taxaAnterior);
            varTempo = CalculadorDesempenho.CalcularVariacaoVolume(tempoAtual, tempoAnterior);
            varRitmoHoras = CalculadorDesempenho.CalcularVariacaoVolume(horasPorDiaAtual, horasPorDiaAnterior);
        }

        var indicadores = new IndicadoresDesempenhoResponse(
            feitasAtual,
            acertadasAtual,
            taxaAtual,
            tempoAtual,
            horasPorDiaAtual,
            questoesPorDiaAtual,
            diasNoPeriodo,
            janela.PossuiComparacao,
            varQuestoes,
            varTaxa,
            varTempo,
            varRitmoHoras);

        var (pontosVolume, agrupadoPorSemana) = CalculadorDesempenho.MontarSerieVolumeDiario(
            janela,
            agregadosAtuais);

        var acertoPorMateria = brutos.AgregadosMateriasPeriodoAtual
            .Select(m =>
            {
                var taxa = CalculadorMetricasEstudo.CalcularTaxaAcerto(m.QuestoesFeitas, m.QuestoesAcertadas);
                return new AcertoMateriaResponse(
                    m.MateriaId,
                    m.Sigla,
                    m.Nome,
                    m.QuestoesFeitas,
                    m.QuestoesAcertadas,
                    taxa,
                    taxa >= metaTaxaAcerto);
            })
            .OrderByDescending(m => m.TaxaAcertoPercentual)
            .ThenByDescending(m => m.QuestoesFeitas)
            .ToList();

        var evolucaoAcerto = CalculadorDesempenho.MontarSerieEvolucaoAcerto(
            agregadosAtuais,
            agrupadoPorSemana);

        DateOnly? dataInicioEfetiva = janela.DataInicioAtual
            ?? (agregadosAtuais.Count > 0 ? agregadosAtuais.Min(a => a.DataSessao) : null);
        DateOnly? dataFimEfetiva = janela.DataFimAtual
            ?? (agregadosAtuais.Count > 0 ? agregadosAtuais.Max(a => a.DataSessao) : null);

        return new PainelDesempenhoResponse(
            PossuiConcursoAtivo: true,
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            brutos.TotalSessoesNoConcurso,
            possuiSessoesNoPeriodo,
            periodo,
            dataInicioEfetiva,
            dataFimEfetiva,
            metaTaxaAcerto,
            indicadores,
            pontosVolume,
            agrupadoPorSemana,
            acertoPorMateria,
            evolucaoAcerto);
    }
}
