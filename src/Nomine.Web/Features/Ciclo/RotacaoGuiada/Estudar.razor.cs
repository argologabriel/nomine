using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public partial class Estudar : ComponentBase
{
    [Inject]
    private IRotacaoGuiadaService Service { get; set; } = default!;

    private RotacaoGuiadaResponse? Rotacao { get; set; }
    private int? TopicoSelecionadoId { get; set; }
    private bool Carregando { get; set; } = true;
    private bool Processando { get; set; }
    private string? MensagemErro { get; set; }
    private string? MensagemSucesso { get; set; }

    private TopicoSugeridoResponse? TopicoSelecionado =>
        Rotacao is null
            ? null
            : Rotacao.TopicosFolhaMateria.FirstOrDefault(t => t.Id == TopicoSelecionadoId)
              ?? Rotacao.TopicoSugerido;

    protected override async Task OnInitializedAsync()
    {
        await CarregarAsync();
    }

    private async Task CarregarAsync()
    {
        Carregando = true;
        MensagemErro = null;

        try
        {
            Rotacao = await Service.ObterRotacaoAtualAsync();
            SincronizarTopicoSelecionado();
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (RecursoNaoEncontradoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (Exception)
        {
            MensagemErro = "Não foi possível carregar a rotação de estudos. Tente novamente.";
        }
        finally
        {
            Carregando = false;
        }
    }

    private async Task AvancarBlocoAsync(bool concluido)
    {
        if (Processando || Rotacao?.BlocoAtual is null)
        {
            return;
        }

        Processando = true;
        MensagemErro = null;
        MensagemSucesso = null;

        var materiaAnterior = Rotacao.BlocoAtual.NomeMateria;

        try
        {
            Rotacao = await Service.AvancarBlocoAsync(new AvancarBlocoCicloRequest
            {
                BlocoId = Rotacao.BlocoAtual.BlocoId,
                Concluido = concluido
            });

            SincronizarTopicoSelecionado();

            MensagemSucesso = concluido
                ? $"Bloco de {materiaAnterior} concluído! Rotação avançada para o próximo bloco ativo."
                : $"Bloco de {materiaAnterior} pulado. Rotação avançada para o próximo bloco ativo.";
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (RecursoNaoEncontradoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (Exception)
        {
            MensagemErro = "Não foi possível avançar o bloco do ciclo. Tente novamente.";
        }
        finally
        {
            Processando = false;
        }
    }

    private void SelecionarTopico(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var id))
        {
            TopicoSelecionadoId = id;
        }
    }

    private void SincronizarTopicoSelecionado()
    {
        TopicoSelecionadoId = Rotacao?.TopicoSugerido?.Id;
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemSucesso = null;
    }

    private static string FormatarDuracao(int minutos)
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

        return resto == 0 ? $"{horas}h" : $"{horas}h {resto}min";
    }
}
