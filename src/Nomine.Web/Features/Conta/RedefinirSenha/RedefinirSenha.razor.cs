using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Conta.RedefinirSenha;

public partial class RedefinirSenha : ComponentBase
{
    [Inject]
    private IRedefinirSenhaService RedefinirSenhaService { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "email")]
    private string? EmailQuery { get; set; }

    [SupplyParameterFromQuery(Name = "token")]
    private string? TokenQuery { get; set; }

    [SupplyParameterFromForm(FormName = "redefinir-senha")]
    private RedefinirSenhaRequest Requisicao { get; set; } = default!;

    private string? MensagemErro { get; set; }
    private string? MensagemSucesso { get; set; }
    private bool LinkInvalido { get; set; }

    protected override void OnInitialized()
    {
        Requisicao ??= new RedefinirSenhaRequest();

        if (string.IsNullOrWhiteSpace(Requisicao.Email) && !string.IsNullOrWhiteSpace(EmailQuery))
        {
            Requisicao.Email = EmailQuery;
        }

        if (string.IsNullOrWhiteSpace(Requisicao.Token) && !string.IsNullOrWhiteSpace(TokenQuery))
        {
            Requisicao.Token = TokenQuery;
        }

        LinkInvalido = string.IsNullOrWhiteSpace(Requisicao.Email)
            || string.IsNullOrWhiteSpace(Requisicao.Token);
    }

    private async Task RedefinirAsync()
    {
        MensagemErro = null;

        try
        {
            var resposta = await RedefinirSenhaService.ExecutarAsync(Requisicao);
            MensagemSucesso = resposta.Mensagem;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
    }
}
