using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.Cadastrar;

public partial class Cadastrar : ComponentBase
{
    [Inject]
    private ICadastrarService CadastrarService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromForm(FormName = "cadastro-conta")]
    private CadastrarRequest Requisicao { get; set; } = default!;

    private string? MensagemErro { get; set; }

    protected override void OnInitialized()
    {
        Requisicao ??= new CadastrarRequest();
    }

    private async Task CadastrarAsync()
    {
        MensagemErro = null;
        var cadastrado = false;

        try
        {
            await CadastrarService.ExecutarAsync(Requisicao);
            cadastrado = true;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }

        if (cadastrado)
        {
            NavigationManager.NavigateTo("/", forceLoad: true);
        }
    }
}
