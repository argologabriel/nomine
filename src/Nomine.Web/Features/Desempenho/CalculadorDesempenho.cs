using System.Globalization;
using Nomine.Web.Features.Desempenho.PainelDesempenho;
using Nomine.Web.Features.Sessoes;

namespace Nomine.Web.Features.Desempenho;

public sealed record AgregadoDiarioBruto(
    DateOnly DataSessao,
    int TempoMinutos,
    int QuestoesFeitas,
    int QuestoesAcertadas);

public sealed record JanelaPeriodoDesempenho(
    PeriodoDesempenho Periodo,
    DateOnly? DataInicioAtual,
    DateOnly? DataFimAtual,
    DateOnly? DataInicioAnterior,
    DateOnly? DataFimAnterior,
    bool PossuiComparacao,
    int? DiasFixosNoPeriodo);

public static class CalculadorDesempenho
{
    private static readonly CultureInfo CulturaPtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static DateOnly CalcularInicioSemanaAtual(DateOnly hoje)
    {
        var deslocamentoSegunda = ((int)hoje.DayOfWeek + 6) % 7;
        return hoje.AddDays(-deslocamentoSegunda);
    }

    public static (int DiasConsecutivos, bool EstudouHoje) CalcularSequenciaDias(
        IReadOnlyList<DateOnly> datasDistintasDescendentes,
        DateOnly hoje)
    {
        if (datasDistintasDescendentes.Count == 0)
        {
            return (0, false);
        }

        var datasValidas = datasDistintasDescendentes
            .Where(d => d <= hoje)
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        if (datasValidas.Count == 0)
        {
            return (0, false);
        }

        var maisRecente = datasValidas[0];
        var ontem = hoje.AddDays(-1);
        if (maisRecente < ontem)
        {
            return (0, false);
        }

        var sequencia = 0;
        var esperada = maisRecente;

        foreach (var data in datasValidas)
        {
            if (data == esperada)
            {
                sequencia++;
                esperada = esperada.AddDays(-1);
            }
            else if (data < esperada)
            {
                break;
            }
        }

        return (sequencia, maisRecente == hoje);
    }

    public static JanelaPeriodoDesempenho CalcularJanela(PeriodoDesempenho periodo, DateOnly hoje) =>
        periodo switch
        {
            PeriodoDesempenho.Hoje => new JanelaPeriodoDesempenho(
                PeriodoDesempenho.Hoje,
                hoje,
                hoje,
                hoje.AddDays(-1),
                hoje.AddDays(-1),
                PossuiComparacao: true,
                DiasFixosNoPeriodo: 1),

            PeriodoDesempenho.Ultimos7Dias => new JanelaPeriodoDesempenho(
                PeriodoDesempenho.Ultimos7Dias,
                hoje.AddDays(-6),
                hoje,
                hoje.AddDays(-13),
                hoje.AddDays(-7),
                PossuiComparacao: true,
                DiasFixosNoPeriodo: 7),

            PeriodoDesempenho.Ultimos30Dias => new JanelaPeriodoDesempenho(
                PeriodoDesempenho.Ultimos30Dias,
                hoje.AddDays(-29),
                hoje,
                hoje.AddDays(-59),
                hoje.AddDays(-30),
                PossuiComparacao: true,
                DiasFixosNoPeriodo: 30),

            _ => new JanelaPeriodoDesempenho(
                PeriodoDesempenho.TodoPeriodo,
                null,
                null,
                null,
                null,
                PossuiComparacao: false,
                DiasFixosNoPeriodo: null)
        };

    public static int CalcularDiasParaRitmo(
        JanelaPeriodoDesempenho janela,
        IReadOnlyList<AgregadoDiarioBruto> agregadosAtuais,
        DateOnly hoje)
    {
        if (janela.DiasFixosNoPeriodo.HasValue)
        {
            return janela.DiasFixosNoPeriodo.Value;
        }

        if (agregadosAtuais.Count == 0)
        {
            return 1;
        }

        var primeiraData = agregadosAtuais.Min(a => a.DataSessao);
        return Math.Max(1, hoje.DayNumber - primeiraData.DayNumber + 1);
    }

    public static VariacaoIndicadorResponse CalcularVariacaoVolume(decimal atual, decimal anterior)
    {
        if (anterior <= 0m)
        {
            if (atual > 0m)
            {
                return new VariacaoIndicadorResponse(
                    DirecaoVariacao.Positiva,
                    "Novo no período");
            }

            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Neutra,
                "Sem variação");
        }

        var percentual = Math.Round((atual - anterior) * 100m / anterior, 1, MidpointRounding.AwayFromZero);
        if (percentual > 0m)
        {
            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Positiva,
                $"+{percentual.ToString("0.#", CulturaPtBr)}% vs período anterior");
        }

        if (percentual < 0m)
        {
            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Negativa,
                $"{percentual.ToString("0.#", CulturaPtBr)}% vs período anterior");
        }

        return new VariacaoIndicadorResponse(
            DirecaoVariacao.Neutra,
            "0% vs período anterior");
    }

    public static VariacaoIndicadorResponse? CalcularVariacaoTaxaAcerto(
        decimal? taxaAtual,
        decimal? taxaAnterior)
    {
        if (!taxaAtual.HasValue)
        {
            return null;
        }

        if (!taxaAnterior.HasValue)
        {
            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Neutra,
                "Sem base anterior");
        }

        var diferencaPp = Math.Round(taxaAtual.Value - taxaAnterior.Value, 1, MidpointRounding.AwayFromZero);
        if (diferencaPp > 0m)
        {
            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Positiva,
                $"+{diferencaPp.ToString("0.#", CulturaPtBr)} p.p. vs anterior");
        }

        if (diferencaPp < 0m)
        {
            return new VariacaoIndicadorResponse(
                DirecaoVariacao.Negativa,
                $"{diferencaPp.ToString("0.#", CulturaPtBr)} p.p. vs anterior");
        }

        return new VariacaoIndicadorResponse(
            DirecaoVariacao.Neutra,
            "0 p.p. vs anterior");
    }

    public static (IReadOnlyList<PontoVolumeDiarioResponse> Pontos, bool AgrupadoPorSemana) MontarSerieVolumeDiario(
        JanelaPeriodoDesempenho janela,
        IReadOnlyList<AgregadoDiarioBruto> agregadosAtuais)
    {
        if (agregadosAtuais.Count == 0 && !janela.DataInicioAtual.HasValue)
        {
            return ([], false);
        }

        var mapa = agregadosAtuais
            .GroupBy(a => a.DataSessao)
            .ToDictionary(
                g => g.Key,
                g => (
                    Tempo: g.Sum(x => x.TempoMinutos),
                    Questoes: g.Sum(x => x.QuestoesFeitas)));

        if (janela.DataInicioAtual.HasValue && janela.DataFimAtual.HasValue)
        {
            var pontos = new List<PontoVolumeDiarioResponse>();
            var data = janela.DataInicioAtual.Value;
            var fim = janela.DataFimAtual.Value;

            while (data <= fim)
            {
                var dados = mapa.TryGetValue(data, out var encontrado) ? encontrado : (0, 0);
                pontos.Add(new PontoVolumeDiarioResponse(
                    data.ToString("dd/MM", CulturaPtBr),
                    dados.Item1,
                    dados.Item2));
                data = data.AddDays(1);
            }

            return (pontos, false);
        }

        var ordenados = agregadosAtuais.OrderBy(a => a.DataSessao).ToList();
        var primeira = ordenados[0].DataSessao;
        var ultima = ordenados[^1].DataSessao;
        var spanDias = ultima.DayNumber - primeira.DayNumber + 1;

        if (spanDias > 90)
        {
            var porSemana = ordenados
                .GroupBy(a => CalcularInicioSemanaAtual(a.DataSessao))
                .OrderBy(g => g.Key)
                .Select(g => new PontoVolumeDiarioResponse(
                    $"Sem. {g.Key.ToString("dd/MM/yy", CulturaPtBr)}",
                    g.Sum(x => x.TempoMinutos),
                    g.Sum(x => x.QuestoesFeitas)))
                .ToList();

            return (porSemana, true);
        }

        var formato = primeira.Year == ultima.Year ? "dd/MM" : "dd/MM/yy";
        var diarios = ordenados
            .GroupBy(a => a.DataSessao)
            .OrderBy(g => g.Key)
            .Select(g => new PontoVolumeDiarioResponse(
                g.Key.ToString(formato, CulturaPtBr),
                g.Sum(x => x.TempoMinutos),
                g.Sum(x => x.QuestoesFeitas)))
            .ToList();

        return (diarios, false);
    }

    public static IReadOnlyList<PontoEvolucaoAcertoResponse> MontarSerieEvolucaoAcerto(
        IReadOnlyList<AgregadoDiarioBruto> agregadosAtuais,
        bool agruparPorSemana)
    {
        var comQuestoes = agregadosAtuais
            .Where(a => a.QuestoesFeitas > 0)
            .OrderBy(a => a.DataSessao)
            .ToList();

        if (comQuestoes.Count == 0)
        {
            return [];
        }

        if (agruparPorSemana)
        {
            return comQuestoes
                .GroupBy(a => CalcularInicioSemanaAtual(a.DataSessao))
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var feitas = g.Sum(x => x.QuestoesFeitas);
                    var acertadas = g.Sum(x => x.QuestoesAcertadas);
                    return new PontoEvolucaoAcertoResponse(
                        $"Sem. {g.Key.ToString("dd/MM/yy", CulturaPtBr)}",
                        feitas,
                        acertadas,
                        CalculadorMetricasEstudo.CalcularTaxaAcerto(feitas, acertadas));
                })
                .ToList();
        }

        var formato = comQuestoes[0].DataSessao.Year == comQuestoes[^1].DataSessao.Year
            ? "dd/MM"
            : "dd/MM/yy";

        return comQuestoes
            .GroupBy(a => a.DataSessao)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var feitas = g.Sum(x => x.QuestoesFeitas);
                var acertadas = g.Sum(x => x.QuestoesAcertadas);
                return new PontoEvolucaoAcertoResponse(
                    g.Key.ToString(formato, CulturaPtBr),
                    feitas,
                    acertadas,
                    CalculadorMetricasEstudo.CalcularTaxaAcerto(feitas, acertadas));
            })
            .ToList();
    }
}
