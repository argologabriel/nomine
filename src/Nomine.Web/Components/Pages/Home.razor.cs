using Microsoft.AspNetCore.Components;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject]
    private IUsuarioAtualService UsuarioAtualService { get; set; } = default!;

    private string NomeUsuario { get; set; } = "Estudante";

    protected override async Task OnInitializedAsync()
    {
        var nome = await UsuarioAtualService.ObterNomeExibicaoAsync();
        if (!string.IsNullOrWhiteSpace(nome))
        {
            NomeUsuario = nome;
        }
    }
}
