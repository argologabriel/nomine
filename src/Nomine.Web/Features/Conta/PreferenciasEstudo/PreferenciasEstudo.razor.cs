using Microsoft.AspNetCore.Components;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public partial class PreferenciasEstudo : ComponentBase
{
    [Inject]
    private IPreferenciasEstudoService PreferenciasService { get; set; } = default!;

    private SalvarPreferenciasEstudoRequest Requisicao { get; set; } = new();
    private bool Carregando { get; set; } = true;
    private bool Salvando { get; set; }
    private string? MensagemSucesso { get; set; }
    private string? MensagemErro { get; set; }

    private decimal TotalSemanalCalculado =>
        Requisicao.HorasSegunda +
        Requisicao.HorasTerca +
        Requisicao.HorasQuarta +
        Requisicao.HorasQuinta +
        Requisicao.HorasSexta +
        Requisicao.HorasSabado +
        Requisicao.HorasDomingo;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var preferencias = await PreferenciasService.ObterAsync();
            PreencherFormulario(preferencias);
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Carregando = false;
        }
    }

    private void AlterarModo(ModoDisponibilidadeSemanal novoModo)
    {
        Requisicao.ModoDisponibilidade = novoModo;
        LimparAlertas();
    }

    private async Task SalvarAsync()
    {
        LimparAlertas();
        Salvando = true;

        try
        {
            var salvo = await PreferenciasService.SalvarAsync(Requisicao);
            PreencherFormulario(salvo);
            MensagemSucesso = "Preferências de estudo salvas com sucesso.";
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (RecursoNaoEncontradoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Salvando = false;
        }
    }

    private void PreencherFormulario(PreferenciasEstudoResponse dados)
    {
        Requisicao = new SalvarPreferenciasEstudoRequest
        {
            MetaTaxaAcerto = dados.MetaTaxaAcerto,
            ModoDisponibilidade = dados.ModoDisponibilidade,
            HorasSemanaisTotais = dados.HorasSemanaisTotais,
            HorasSegunda = dados.HorasSegunda,
            HorasTerca = dados.HorasTerca,
            HorasQuarta = dados.HorasQuarta,
            HorasQuinta = dados.HorasQuinta,
            HorasSexta = dados.HorasSexta,
            HorasSabado = dados.HorasSabado,
            HorasDomingo = dados.HorasDomingo
        };
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemSucesso = null;
    }
}
