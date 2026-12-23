using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.Login;

public partial class Login : ComponentBase
{
    [Inject]
    private ILoginService LoginService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "returnUrl")]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromForm(FormName = "login-conta")]
    private LoginRequest Requisicao { get; set; } = default!;

    private string? MensagemErro { get; set; }

    protected override void OnInitialized()
    {
        Requisicao ??= new LoginRequest();
    }

    private async Task EntrarAsync()
    {
        MensagemErro = null;
        string? urlDestino = null;

        try
        {
            var resposta = await LoginService.ExecutarAsync(Requisicao, ReturnUrl);
            urlDestino = resposta.UrlDestino;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }

        if (!string.IsNullOrWhiteSpace(urlDestino))
        {
            NavigationManager.NavigateTo(urlDestino, forceLoad: true);
        }
    }
}
