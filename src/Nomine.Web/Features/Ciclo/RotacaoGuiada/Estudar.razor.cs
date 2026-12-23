using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes.RegistrarSessao;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public partial class Estudar : ComponentBase
{
    [Inject]
    private IRotacaoGuiadaService Service { get; set; } = default!;

    private RotacaoGuiadaResponse? Rotacao { get; set; }
    private int? TopicoSelecionadoId { get; set; }
    private int? TempoCronometradoMinutos { get; set; }
    private int VersaoTempoCronometrado { get; set; }
    private bool Carregando { get; set; } = true;
    private bool Processando { get; set; }
    private string? MensagemErro { get; set; }
    private string? MensagemSucesso { get; set; }

    private TopicoSugeridoResponse? TopicoSelecionado =>
        Rotacao is null
            ? null
            : Rotacao.TopicosFolhaMateria.FirstOrDefault(t => t.Id == TopicoSelecionadoId)
              ?? Rotacao.TopicoSugerido;

    private string ChaveCronometro =>
        Rotacao?.BlocoAtual is null
            ? "padrao"
            : $"{Rotacao.ConcursoId ?? 0}:{Rotacao.BlocoAtual.BlocoId}";

    private OpcoesRegistroSessaoResponse? OpcoesRegistroParaBloco
    {
        get
        {
            if (Rotacao?.BlocoAtual is null || Rotacao.TopicosFolhaMateria.Count == 0)
            {
                return null;
            }

            var bloco = Rotacao.BlocoAtual;
            var topicos = Rotacao.TopicosFolhaMateria
                .Select(t => new TopicoFolhaOpcaoResponse(
                    t.Id,
                    bloco.MateriaId,
                    t.TopicoPaiId,
                    t.TopicoPaiTitulo,
                    t.Titulo,
                    t.CaminhoExibicao,
                    t.Materiais))
                .ToList();

            return new OpcoesRegistroSessaoResponse(
                PossuiConcursoAtivo: true,
                Rotacao.ConcursoId,
                Rotacao.NomeConcurso,
                Rotacao.CargoOrgao,
                [
                    new MateriaOpcaoRegistroResponse(
                        bloco.MateriaId,
                        bloco.NomeMateria,
                        bloco.SiglaMateria,
                        topicos)
                ]);
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await CarregarAsync();
    }

    private async Task CarregarAsync(bool preservarTopicoSelecionado = false)
    {
        Carregando = !preservarTopicoSelecionado;
        MensagemErro = null;

        var topicoAnteriorId = TopicoSelecionadoId;

        try
        {
            Rotacao = await Service.ObterRotacaoAtualAsync();

            if (preservarTopicoSelecionado
                && topicoAnteriorId.HasValue
                && Rotacao.TopicosFolhaMateria.Any(t => t.Id == topicoAnteriorId.Value))
            {
                TopicoSelecionadoId = topicoAnteriorId;
            }
            else
            {
                SincronizarTopicoSelecionado();
            }
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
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
            TempoCronometradoMinutos = null;

            MensagemSucesso = concluido
                ? $"Bloco de {materiaAnterior} concluído! Rotação avançada para o próximo bloco ativo."
                : $"Bloco de {materiaAnterior} pulado. Rotação avançada para o próximo bloco ativo.";
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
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

    private void AoFinalizarCronometro(int minutos)
    {
        TempoCronometradoMinutos = minutos;
        VersaoTempoCronometrado++;
    }

    private async Task AoRegistrarSessaoAsync(RegistrarSessaoResponse resposta)
    {
        var materiaAnterior = Rotacao?.BlocoAtual?.NomeMateria;

        if (resposta.BlocoCicloAvancado)
        {
            TempoCronometradoMinutos = null;
            await CarregarAsync(preservarTopicoSelecionado: false);
            MensagemSucesso = !string.IsNullOrWhiteSpace(materiaAnterior)
                ? $"Sessão registrada e bloco de {materiaAnterior} concluído! Rotação avançada para o próximo bloco ativo."
                : "Sessão registrada e bloco concluído! Rotação avançada.";
        }
        else
        {
            await CarregarAsync(preservarTopicoSelecionado: true);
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
