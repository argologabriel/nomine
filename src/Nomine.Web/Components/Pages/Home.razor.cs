using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Concursos.ListarConcursos;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject]
    private IUsuarioAtualService UsuarioAtualService { get; set; } = default!;

    [Inject]
    private IListarConcursosService ConcursosService { get; set; } = default!;

    private string NomeUsuario { get; set; } = "Estudante";
    private ConcursoAtivoResponse? ConcursoAtivo { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var nome = await UsuarioAtualService.ObterNomeExibicaoAsync();
        if (!string.IsNullOrWhiteSpace(nome))
        {
            NomeUsuario = nome;
        }

        try
        {
            ConcursoAtivo = await ConcursosService.ObterAtivoAsync();
        }
        catch (AcessoNegadoException)
        {
            ConcursoAtivo = null;
        }
    }
}
