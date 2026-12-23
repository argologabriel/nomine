using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public partial class GerenciarCiclo : ComponentBase
{
    [Inject]
    private IGerenciarCicloService Service { get; set; } = default!;

    private CicloEstudoResponse? Ciclo { get; set; }
    private bool Carregando { get; set; } = true;
    private bool Processando { get; set; }
    private bool ExibirConfirmacaoRegerar { get; set; }
    private string? MensagemErro { get; set; }
    private string? MensagemSucesso { get; set; }

    private static IReadOnlyList<int> DuracoesPermitidas => GeradorCicloEstudos.DuracoesPermitidas;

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
            Ciclo = await Service.ObterCicloAtivoAsync();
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
            MensagemErro = "Não foi possível carregar o Ciclo de Estudos. Tente novamente.";
        }
        finally
        {
            Carregando = false;
        }
    }

    private async Task ReordenarPorArrasteAsync(IReadOnlyList<int> idsOrdenados)
    {
        if (Processando || idsOrdenados.Count == 0)
        {
            return;
        }

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.ReordenarBlocosAsync(new ReordenarBlocosCicloRequest
                {
                    BlocosIdsOrdenados = [.. idsOrdenados]
                });
            },
            "Ordem dos blocos atualizada.");
    }

    private async Task MoverBlocoAsync(int indiceAtual, int deslocamento)
    {
        if (Processando || Ciclo is null)
        {
            return;
        }

        var novoIndice = indiceAtual + deslocamento;
        if (indiceAtual < 0 || novoIndice < 0 || novoIndice >= Ciclo.Blocos.Count)
        {
            return;
        }

        var ids = Ciclo.Blocos.Select(b => b.Id).ToList();
        (ids[indiceAtual], ids[novoIndice]) = (ids[novoIndice], ids[indiceAtual]);

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.ReordenarBlocosAsync(new ReordenarBlocosCicloRequest
                {
                    BlocosIdsOrdenados = ids
                });
            },
            "Ordem dos blocos atualizada.");
    }

    private async Task AlterarDuracaoBlocoAsync(int blocoId, ChangeEventArgs e)
    {
        if (Processando || !int.TryParse(e.Value?.ToString(), out var duracao))
        {
            return;
        }

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.AtualizarDuracaoBlocoAsync(new AtualizarDuracaoBlocoRequest
                {
                    BlocoId = blocoId,
                    DuracaoMinutos = duracao
                });
            },
            "Duração do bloco atualizada.");
    }

    private async Task AlterarPesoMateriaAsync(int materiaId, ChangeEventArgs e)
    {
        if (Processando || !int.TryParse(e.Value?.ToString(), out var peso))
        {
            return;
        }

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.AtualizarPesoMateriaAsync(new AtualizarPesoMateriaCicloRequest
                {
                    MateriaId = materiaId,
                    Peso = peso
                });
            },
            "Peso da matéria atualizado e sincronizado com o Edital Verticalizado.");
    }

    private async Task AlternarPausaMateriaAsync(int materiaId, bool pausar)
    {
        if (Processando)
        {
            return;
        }

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.AlternarPausaMateriaAsync(new AlternarPausaMateriaCicloRequest
                {
                    MateriaId = materiaId,
                    Pausada = pausar
                });
            },
            pausar ? "Matéria pausada no ciclo." : "Matéria reativada no ciclo.");
    }

    private void AbrirConfirmacaoRegerar()
    {
        LimparAlertas();
        ExibirConfirmacaoRegerar = true;
    }

    private void CancelarConfirmacaoRegerar()
    {
        if (!Processando)
        {
            ExibirConfirmacaoRegerar = false;
        }
    }

    private async Task ConfirmarRegerarCicloAsync()
    {
        if (Processando)
        {
            return;
        }

        await ExecutarMutacaoAsync(
            async () =>
            {
                Ciclo = await Service.RegerarCicloAsync();
                ExibirConfirmacaoRegerar = false;
            },
            "Ciclo de estudos regerado com sucesso.");

        ExibirConfirmacaoRegerar = false;
    }

    private async Task ExecutarMutacaoAsync(Func<Task> acao, string mensagemSucesso)
    {
        Processando = true;
        MensagemErro = null;
        MensagemSucesso = null;

        try
        {
            await acao();
            MensagemSucesso = mensagemSucesso;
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
            MensagemErro = "Não foi possível concluir a operação. Tente novamente.";
        }
        finally
        {
            Processando = false;
        }
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemSucesso = null;
    }

    private static string ObterClasseItemBloco(BlocoCicloItemResponse bloco)
    {
        if (bloco.MateriaPausada)
        {
            return "bg-light text-body-secondary opacity-75";
        }

        if (bloco.EhBlocoAtual)
        {
            return "border-start border-4 border-primary bg-primary-subtle bg-opacity-25";
        }

        return string.Empty;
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
