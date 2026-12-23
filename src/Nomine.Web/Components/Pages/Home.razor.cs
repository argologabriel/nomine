using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Desempenho.ResumoInicial;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject]
    private IUsuarioAtualService UsuarioAtualService { get; set; } = default!;

    [Inject]
    private IResumoInicialService ResumoInicialService { get; set; } = default!;

    private string NomeUsuario { get; set; } = "Estudante";
    private ResumoInicialResponse? Resumo { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var nome = await UsuarioAtualService.ObterNomeExibicaoAsync();
        if (!string.IsNullOrWhiteSpace(nome))
        {
            NomeUsuario = nome;
        }

        try
        {
            Resumo = await ResumoInicialService.ObterResumoAtivoAsync();
        }
        catch (AcessoNegadoException)
        {
            Resumo = null;
        }
    }

    private static string FormatarTempo(int minutos)
    {
        if (minutos <= 0)
        {
            return "0h";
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
