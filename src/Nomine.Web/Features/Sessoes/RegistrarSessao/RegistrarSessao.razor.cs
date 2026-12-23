using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public partial class RegistrarSessao : ComponentBase
{
    [Inject]
    private IRegistrarSessaoService Service { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "materiaId")]
    public int? MateriaId { get; set; }

    [SupplyParameterFromQuery(Name = "topicoId")]
    public int? TopicoId { get; set; }

    [SupplyParameterFromQuery(Name = "materialId")]
    public int? MaterialId { get; set; }

    private OpcoesRegistroSessaoResponse? Opcoes { get; set; }
    private bool Carregando { get; set; } = true;
    private string? MensagemErro { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await CarregarOpcoesAsync();
    }

    private async Task CarregarOpcoesAsync()
    {
        Carregando = true;
        MensagemErro = null;

        try
        {
            Opcoes = await Service.ObterOpcoesAsync();
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível carregar as opções de registro de sessão.";
        }
        finally
        {
            Carregando = false;
        }
    }

    private async Task AoRegistrarSessaoAsync(RegistrarSessaoResponse _)
    {
        try
        {
            Opcoes = await Service.ObterOpcoesAsync();
        }
        catch
        {
            // Mantém o estado já exibido se a atualização em segundo plano falhar.
        }
    }

    private void LimparErro() => MensagemErro = null;
}
