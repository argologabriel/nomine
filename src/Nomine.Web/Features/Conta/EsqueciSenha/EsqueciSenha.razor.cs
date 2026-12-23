using Microsoft.AspNetCore.Components;

namespace Nomine.Web.Features.Conta.EsqueciSenha;

public partial class EsqueciSenha : ComponentBase
{
    [Inject]
    private IEsqueciSenhaService EsqueciSenhaService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromForm(FormName = "esqueci-senha")]
    private EsqueciSenhaRequest Requisicao { get; set; } = default!;

    private string? MensagemConfirmacao { get; set; }

    protected override void OnInitialized()
    {
        Requisicao ??= new EsqueciSenhaRequest();
    }

    private async Task SolicitarAsync()
    {
        var resposta = await EsqueciSenhaService.ExecutarAsync(Requisicao, NavigationManager.BaseUri);
        MensagemConfirmacao = resposta.Mensagem;
    }
}
