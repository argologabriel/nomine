using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Concursos.ListarConcursos;

public partial class ListarConcursos : ComponentBase
{
    [Inject]
    private IListarConcursosService ConcursosService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    private IReadOnlyList<ConcursoResumoResponse> Concursos { get; set; } = [];
    private CriarConcursoRequest RequisicaoCriacao { get; set; } = new();
    private EditarConcursoRequest RequisicaoEdicao { get; set; } = new();

    private bool Carregando { get; set; } = true;
    private bool Processando { get; set; }
    private bool ExibirFormularioCriacao { get; set; }
    private bool ExibirFormularioEdicao { get; set; }
    private int? ConcursoParaExcluirId { get; set; }
    private string? MensagemSucesso { get; set; }
    private string? MensagemErro { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await CarregarConcursosAsync();
    }

    private async Task CarregarConcursosAsync()
    {
        Carregando = true;
        try
        {
            Concursos = await ConcursosService.ListarAsync();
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

    private void AbrirFormularioCriacao()
    {
        LimparAlertas();
        ExibirFormularioEdicao = false;
        ConcursoParaExcluirId = null;
        RequisicaoCriacao = new CriarConcursoRequest();
        ExibirFormularioCriacao = true;
    }

    private void AbrirFormularioEdicao(ConcursoResumoResponse concurso)
    {
        LimparAlertas();
        ExibirFormularioCriacao = false;
        ConcursoParaExcluirId = null;
        RequisicaoEdicao = new EditarConcursoRequest
        {
            Id = concurso.Id,
            Nome = concurso.Nome,
            CargoOrgao = concurso.CargoOrgao,
            Banca = concurso.Banca,
            DataProva = concurso.DataProva
        };
        ExibirFormularioEdicao = true;
    }

    private void FecharFormularios()
    {
        ExibirFormularioCriacao = false;
        ExibirFormularioEdicao = false;
    }

    private async Task CriarAsync()
    {
        LimparAlertas();
        Processando = true;
        var ativadoAutomaticamente = false;

        try
        {
            var criado = await ConcursosService.CriarAsync(RequisicaoCriacao);
            ativadoAutomaticamente = criado.Ativo;
            ExibirFormularioCriacao = false;
            RequisicaoCriacao = new CriarConcursoRequest();
            await CarregarConcursosAsync();
            MensagemSucesso = $"Concurso \"{criado.Nome}\" criado com sucesso.";
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }

        if (ativadoAutomaticamente)
        {
            NavigationManager.NavigateTo("/concursos", forceLoad: true);
        }
    }

    private async Task SalvarEdicaoAsync()
    {
        LimparAlertas();
        Processando = true;
        var editouAtivo = Concursos.Any(c => c.Id == RequisicaoEdicao.Id && c.Ativo);

        try
        {
            await ConcursosService.EditarAsync(RequisicaoEdicao);
            ExibirFormularioEdicao = false;
            await CarregarConcursosAsync();
            MensagemSucesso = "Concurso atualizado com sucesso.";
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
        finally
        {
            Processando = false;
        }

        if (editouAtivo && string.IsNullOrWhiteSpace(MensagemErro))
        {
            NavigationManager.NavigateTo("/concursos", forceLoad: true);
        }
    }

    private async Task DefinirAtivoAsync(int concursoId)
    {
        LimparAlertas();
        Processando = true;
        var alterado = false;

        try
        {
            await ConcursosService.DefinirAtivoAsync(concursoId);
            alterado = true;
        }
        catch (RecursoNaoEncontradoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }

        if (alterado)
        {
            NavigationManager.NavigateTo("/concursos", forceLoad: true);
        }
    }

    private void SolicitarExclusao(int concursoId)
    {
        LimparAlertas();
        ConcursoParaExcluirId = concursoId;
    }

    private void CancelarExclusao()
    {
        ConcursoParaExcluirId = null;
    }

    private async Task ConfirmarExclusaoAsync(int concursoId)
    {
        LimparAlertas();
        Processando = true;
        var eraAtivo = false;
        var excluido = false;

        try
        {
            eraAtivo = await ConcursosService.ExcluirAsync(concursoId);
            excluido = true;
            ConcursoParaExcluirId = null;
            await CarregarConcursosAsync();
            MensagemSucesso = "Concurso excluído com sucesso.";
        }
        catch (RecursoNaoEncontradoException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }

        if (excluido && eraAtivo)
        {
            NavigationManager.NavigateTo("/concursos", forceLoad: true);
        }
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemSucesso = null;
    }
}
