using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Desempenho.PainelDesempenho;

public enum MetricaVolumeGrafico
{
    TempoMinutos = 1,
    Questoes = 2
}

public partial class PainelDesempenho : ComponentBase
{
    private static readonly (PeriodoDesempenho Periodo, string Rotulo)[] PeriodosDisponiveis =
    [
        (PeriodoDesempenho.Hoje, "Hoje"),
        (PeriodoDesempenho.Ultimos7Dias, "7 dias"),
        (PeriodoDesempenho.Ultimos30Dias, "30 dias"),
        (PeriodoDesempenho.TodoPeriodo, "Todo o período")
    ];

    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web);

    [Inject]
    private IPainelDesempenhoService Service { get; set; } = default!;

    private PeriodoDesempenho PeriodoSelecionado { get; set; } = PeriodoDesempenho.Ultimos7Dias;
    private MetricaVolumeGrafico MetricaVolume { get; set; } = MetricaVolumeGrafico.TempoMinutos;
    private PainelDesempenhoResponse? Painel { get; set; }

    private string ConfiguracaoGraficoVolume { get; set; } = string.Empty;
    private string ConfiguracaoGraficoAcertoMateria { get; set; } = string.Empty;
    private string ConfiguracaoGraficoEvolucaoAcerto { get; set; } = string.Empty;

    private bool Carregando { get; set; } = true;
    private bool Atualizando { get; set; }
    private string? MensagemErro { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await CarregarPainelAsync(carregamentoInicial: true);
    }

    private async Task SelecionarPeriodoAsync(PeriodoDesempenho periodo)
    {
        if (Atualizando || PeriodoSelecionado == periodo)
        {
            return;
        }

        PeriodoSelecionado = periodo;
        await CarregarPainelAsync(carregamentoInicial: false);
    }

    private void AlterarMetricaVolume(MetricaVolumeGrafico metrica)
    {
        if (MetricaVolume == metrica)
        {
            return;
        }

        MetricaVolume = metrica;
        AtualizarConfiguracoesGraficos();
    }

    private async Task CarregarPainelAsync(bool carregamentoInicial)
    {
        if (carregamentoInicial)
        {
            Carregando = true;
        }
        else
        {
            Atualizando = true;
        }

        MensagemErro = null;

        try
        {
            Painel = await Service.ObterPainelAsync(new PainelDesempenhoRequest
            {
                Periodo = PeriodoSelecionado
            });

            AtualizarConfiguracoesGraficos();
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível carregar o painel de desempenho. Tente novamente.";
        }
        finally
        {
            Carregando = false;
            Atualizando = false;
        }
    }

    private void AtualizarConfiguracoesGraficos()
    {
        if (Painel is null || !Painel.PossuiConcursoAtivo || !Painel.PossuiSessoesNoPeriodo)
        {
            ConfiguracaoGraficoVolume = string.Empty;
            ConfiguracaoGraficoAcertoMateria = string.Empty;
            ConfiguracaoGraficoEvolucaoAcerto = string.Empty;
            return;
        }

        ConfiguracaoGraficoVolume = ConstruirConfiguracaoVolume(Painel, MetricaVolume);
        ConfiguracaoGraficoAcertoMateria = ConstruirConfiguracaoAcertoMateria(Painel);
        ConfiguracaoGraficoEvolucaoAcerto = ConstruirConfiguracaoEvolucaoAcerto(Painel);
    }

    private static string ConstruirConfiguracaoVolume(
        PainelDesempenhoResponse painel,
        MetricaVolumeGrafico metrica)
    {
        var ehTempo = metrica == MetricaVolumeGrafico.TempoMinutos;
        var labels = painel.PontosVolumeDiario.Select(p => p.Rotulo).ToArray();
        var dados = painel.PontosVolumeDiario
            .Select(p => ehTempo ? p.TempoMinutos : p.QuestoesFeitas)
            .ToArray();

        var config = new
        {
            type = "bar",
            data = new
            {
                labels,
                datasets = new[]
                {
                    new
                    {
                        label = ehTempo ? "Tempo estudado" : "Questões feitas",
                        data = dados,
                        backgroundColor = ehTempo ? "rgba(13, 110, 253, 0.78)" : "rgba(13, 202, 240, 0.80)",
                        borderColor = ehTempo ? "#0d6efd" : "#0dcaf0",
                        borderWidth = 1,
                        borderRadius = 4,
                        maxBarThickness = 42
                    }
                }
            },
            options = new
            {
                responsive = true,
                maintainAspectRatio = false,
                plugins = new
                {
                    legend = new { display = false }
                },
                scales = new
                {
                    y = new
                    {
                        beginAtZero = true
                    }
                }
            },
            nomineMeta = new
            {
                formatoEixoY = ehTempo ? "minutos" : "questoes"
            }
        };

        return JsonSerializer.Serialize(config, OpcoesJson);
    }

    private static string ConstruirConfiguracaoAcertoMateria(PainelDesempenhoResponse painel)
    {
        if (painel.AcertoPorMateria.Count == 0)
        {
            return string.Empty;
        }

        var labels = painel.AcertoPorMateria.Select(m => m.Sigla).ToArray();
        var dados = painel.AcertoPorMateria.Select(m => m.TaxaAcertoPercentual).ToArray();
        var cores = painel.AcertoPorMateria
            .Select(m => m.AcimaDaMeta ? "rgba(25, 135, 84, 0.82)" : "rgba(255, 193, 7, 0.85)")
            .ToArray();
        var bordas = painel.AcertoPorMateria
            .Select(m => m.AcimaDaMeta ? "#198754" : "#d39e00")
            .ToArray();
        var detalhes = painel.AcertoPorMateria
            .Select(m => $"{m.Nome} — {m.QuestoesAcertadas}/{m.QuestoesFeitas} acertos")
            .ToArray();

        var config = new
        {
            type = "bar",
            data = new
            {
                labels,
                datasets = new[]
                {
                    new
                    {
                        label = "Taxa de acerto",
                        data = dados,
                        backgroundColor = cores,
                        borderColor = bordas,
                        borderWidth = 1,
                        borderRadius = 4,
                        maxBarThickness = 44
                    }
                }
            },
            options = new
            {
                responsive = true,
                maintainAspectRatio = false,
                plugins = new
                {
                    legend = new { display = false }
                },
                scales = new
                {
                    y = new
                    {
                        beginAtZero = true,
                        max = 100
                    }
                }
            },
            nomineMeta = new
            {
                formatoEixoY = "percentual",
                detalhesTooltip = detalhes,
                linhaMeta = new
                {
                    valor = painel.MetaTaxaAcerto,
                    rotulo = $"Meta ({painel.MetaTaxaAcerto:0.#}%)",
                    cor = "#dc3545"
                }
            }
        };

        return JsonSerializer.Serialize(config, OpcoesJson);
    }

    private static string ConstruirConfiguracaoEvolucaoAcerto(PainelDesempenhoResponse painel)
    {
        if (painel.PontosEvolucaoAcerto.Count == 0)
        {
            return string.Empty;
        }

        var labels = painel.PontosEvolucaoAcerto.Select(p => p.Rotulo).ToArray();
        var dados = painel.PontosEvolucaoAcerto.Select(p => p.TaxaAcertoPercentual).ToArray();
        var detalhes = painel.PontosEvolucaoAcerto
            .Select(p => $"{p.QuestoesAcertadas}/{p.QuestoesFeitas} acertos")
            .ToArray();

        var config = new
        {
            type = "line",
            data = new
            {
                labels,
                datasets = new[]
                {
                    new
                    {
                        label = "Taxa de acerto",
                        data = dados,
                        borderColor = "#0d6efd",
                        backgroundColor = "rgba(13, 110, 253, 0.14)",
                        fill = true,
                        tension = 0.25,
                        pointRadius = 4,
                        pointHoverRadius = 6
                    }
                }
            },
            options = new
            {
                responsive = true,
                maintainAspectRatio = false,
                plugins = new
                {
                    legend = new { display = false }
                },
                scales = new
                {
                    y = new
                    {
                        beginAtZero = true,
                        max = 100
                    }
                }
            },
            nomineMeta = new
            {
                formatoEixoY = "percentual",
                detalhesTooltip = detalhes,
                linhaMeta = new
                {
                    valor = painel.MetaTaxaAcerto,
                    rotulo = $"Meta ({painel.MetaTaxaAcerto:0.#}%)",
                    cor = "#dc3545"
                }
            }
        };

        return JsonSerializer.Serialize(config, OpcoesJson);
    }

    private void LimparErro() => MensagemErro = null;

    private static string ObterClasseBadgeVariacao(DirecaoVariacao direcao) =>
        direcao switch
        {
            DirecaoVariacao.Positiva => "text-bg-success-subtle text-success-emphasis border",
            DirecaoVariacao.Negativa => "text-bg-danger-subtle text-danger-emphasis border",
            _ => "text-bg-light text-body-secondary border"
        };

    private static string FormatarTempo(int minutos)
    {
        if (minutos <= 0)
        {
            return "0 min";
        }

        var horas = minutos / 60;
        var resto = minutos % 60;

        if (horas == 0)
        {
            return $"{resto} min";
        }

        return resto == 0 ? $"{horas}h" : $"{horas}h{resto:00}";
    }
}
