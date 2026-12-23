using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;
using Nomine.Web.Features.Sessoes.RegistrarSessao;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public partial class ListarHistorico : ComponentBase
{
    private static readonly TipoAtividadeEstudo[] TiposAtividadeDisponiveis =
    [
        TipoAtividadeEstudo.Teoria,
        TipoAtividadeEstudo.Questoes,
        TipoAtividadeEstudo.Revisao,
        TipoAtividadeEstudo.LeiSeca
    ];

    [Inject]
    private IListarHistoricoService Service { get; set; } = default!;

    [Inject]
    private IRegistrarSessaoService RegistrarSessaoService { get; set; } = default!;

    private ListarHistoricoRequest Filtro { get; set; } = new();
    private ListarHistoricoResponse? Historico { get; set; }
    private OpcoesRegistroSessaoResponse? OpcoesEdicao { get; set; }
    private EditarSessaoRequest RequisicaoEdicao { get; set; } = new();

    private bool Carregando { get; set; } = true;
    private bool CarregandoOpcoesEdicao { get; set; }
    private bool Processando { get; set; }
    private bool ExibirFormularioEdicao { get; set; }
    private bool EditandoSessaoMaterialRemovido { get; set; }
    private int? SessaoParaExcluirId { get; set; }
    private string? MensagemErro { get; set; }
    private string? MensagemSucesso { get; set; }

    private string HojeIso => DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd");

    private bool PossuiFiltrosAtivos =>
        Filtro.MateriaId.HasValue
        || Filtro.TipoAtividade.HasValue
        || Filtro.DataInicial.HasValue
        || Filtro.DataFinal.HasValue
        || !string.IsNullOrWhiteSpace(Filtro.TermoBusca)
        || Filtro.Ordenacao != OrdenacaoHistorico.DataMaisRecente;

    private IReadOnlyList<MateriaOpcaoRegistroResponse> MateriasEdicaoComTopicos =>
        OpcoesEdicao?.Materias.Where(m => m.TopicosFolha.Count > 0).ToList() ?? [];

    private IReadOnlyList<TopicoFolhaOpcaoResponse> TopicosEdicaoMateriaAtual =>
        MateriasEdicaoComTopicos.FirstOrDefault(m => m.Id == RequisicaoEdicao.MateriaId)?.TopicosFolha ?? [];

    private TopicoFolhaOpcaoResponse? TopicoEdicaoAtual =>
        TopicosEdicaoMateriaAtual.FirstOrDefault(t => t.Id == RequisicaoEdicao.TopicoId);

    private IReadOnlyList<MaterialEstudoResponse> MateriaisEdicaoTopicoAtual =>
        TopicoEdicaoAtual?.Materiais ?? [];

    private MaterialEstudoResponse? MaterialEdicaoSelecionado =>
        RequisicaoEdicao.MaterialEstudoId.HasValue
            ? MateriaisEdicaoTopicoAtual.FirstOrDefault(m => m.Id == RequisicaoEdicao.MaterialEstudoId.Value)
            : null;

    private bool ExibirCamposQuestoesEdicao =>
        MaterialEdicaoSelecionado?.Tipo == TipoMaterialEstudo.CadernoQuestoes
        || (MaterialEdicaoSelecionado is null && RequisicaoEdicao.TipoAtividade == TipoAtividadeEstudo.Questoes);

    protected override async Task OnInitializedAsync()
    {
        await CarregarHistoricoAsync(exibirSpinnerPrincipal: true);
    }

    private async Task CarregarHistoricoAsync(bool exibirSpinnerPrincipal = false)
    {
        if (exibirSpinnerPrincipal)
        {
            Carregando = true;
        }
        else
        {
            Processando = true;
        }

        try
        {
            Historico = await Service.ObterHistoricoAsync(Filtro);
            Filtro.Pagina = Historico.PaginaAtual;
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível carregar o histórico de estudos. Tente novamente.";
        }
        finally
        {
            Carregando = false;
            Processando = false;
        }
    }

    private async Task AoAlterarFiltroMateriaAsync(ChangeEventArgs args)
    {
        Filtro.MateriaId = int.TryParse(args.Value?.ToString(), out var id) ? id : null;
        await AplicarFiltrosAsync();
    }

    private async Task AoAlterarFiltroTipoAsync(ChangeEventArgs args)
    {
        Filtro.TipoAtividade = Enum.TryParse<TipoAtividadeEstudo>(args.Value?.ToString(), out var tipo)
            ? tipo
            : null;
        await AplicarFiltrosAsync();
    }

    private async Task AoAlterarOrdenacaoAsync(ChangeEventArgs args)
    {
        Filtro.Ordenacao = Enum.TryParse<OrdenacaoHistorico>(args.Value?.ToString(), out var ordenacao)
            ? ordenacao
            : OrdenacaoHistorico.DataMaisRecente;
        await AplicarFiltrosAsync();
    }

    private async Task AoDigitarBuscaAsync(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await AplicarFiltrosAsync();
        }
    }

    private async Task AplicarFiltrosAsync()
    {
        LimparAlertas();
        SessaoParaExcluirId = null;
        Filtro.Pagina = 1;
        await CarregarHistoricoAsync();
    }

    private async Task LimparFiltrosAsync()
    {
        LimparAlertas();
        SessaoParaExcluirId = null;
        Filtro = new ListarHistoricoRequest();
        await CarregarHistoricoAsync();
    }

    private async Task IrParaPaginaAsync(int pagina)
    {
        if (Historico is null || pagina < 1 || pagina > Historico.TotalPaginas || pagina == Historico.PaginaAtual)
        {
            return;
        }

        LimparAlertas();
        SessaoParaExcluirId = null;
        Filtro.Pagina = pagina;
        await CarregarHistoricoAsync();
    }

    private async Task AbrirEdicaoAsync(ItemHistoricoSessaoResponse item)
    {
        LimparAlertas();
        SessaoParaExcluirId = null;
        ExibirFormularioEdicao = true;
        EditandoSessaoMaterialRemovido = !item.MaterialEstudoId.HasValue && item.PaginaFinal.HasValue;

        RequisicaoEdicao = new EditarSessaoRequest
        {
            SessaoId = item.Id,
            MateriaId = item.MateriaId,
            TopicoId = item.TopicoId,
            MaterialEstudoId = item.MaterialEstudoId,
            TipoAtividade = item.TipoAtividade,
            DataSessao = item.DataSessao,
            DuracaoMinutos = item.DuracaoMinutos,
            PaginaInicial = item.MaterialEstudoId.HasValue ? item.PaginaInicial : null,
            PaginaFinal = item.MaterialEstudoId.HasValue ? item.PaginaFinal : null,
            QuestoesFeitas = item.QuestoesFeitas,
            QuestoesAcertadas = item.QuestoesAcertadas
        };

        if (OpcoesEdicao is null)
        {
            CarregandoOpcoesEdicao = true;
            try
            {
                OpcoesEdicao = await RegistrarSessaoService.ObterOpcoesAsync();
            }
            catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
            {
                MensagemErro = ex.Message;
                ExibirFormularioEdicao = false;
            }
            catch
            {
                MensagemErro = "Não foi possível carregar as opções para edição.";
                ExibirFormularioEdicao = false;
            }
            finally
            {
                CarregandoOpcoesEdicao = false;
            }
        }
    }

    private void FecharEdicao()
    {
        ExibirFormularioEdicao = false;
        EditandoSessaoMaterialRemovido = false;
    }

    private void AoAlterarMateriaEdicao(ChangeEventArgs args)
    {
        if (!int.TryParse(args.Value?.ToString(), out var materiaId))
        {
            return;
        }

        var materia = MateriasEdicaoComTopicos.FirstOrDefault(m => m.Id == materiaId);
        if (materia is null || materia.TopicosFolha.Count == 0)
        {
            return;
        }

        RequisicaoEdicao.MateriaId = materia.Id;
        RequisicaoEdicao.TopicoId = materia.TopicosFolha[0].Id;
        RequisicaoEdicao.MaterialEstudoId = null;
        NormalizarCamposEdicao();
    }

    private void AoAlterarTopicoEdicao(ChangeEventArgs args)
    {
        if (!int.TryParse(args.Value?.ToString(), out var topicoId))
        {
            return;
        }

        RequisicaoEdicao.TopicoId = topicoId;
        RequisicaoEdicao.MaterialEstudoId = null;
        NormalizarCamposEdicao();
    }

    private void AoAlterarMaterialEdicao(ChangeEventArgs args)
    {
        RequisicaoEdicao.MaterialEstudoId = int.TryParse(args.Value?.ToString(), out var materialId)
            ? materialId
            : null;

        NormalizarCamposEdicao();
    }

    private void SelecionarTipoAtividadeEdicao(TipoAtividadeEstudo tipo)
    {
        RequisicaoEdicao.TipoAtividade = tipo;
        if (tipo != TipoAtividadeEstudo.Questoes)
        {
            RequisicaoEdicao.QuestoesFeitas = null;
            RequisicaoEdicao.QuestoesAcertadas = null;
        }
    }

    private void NormalizarCamposEdicao()
    {
        var material = MaterialEdicaoSelecionado;
        if (material is null)
        {
            RequisicaoEdicao.PaginaInicial = null;
            RequisicaoEdicao.PaginaFinal = null;
            if (RequisicaoEdicao.TipoAtividade != TipoAtividadeEstudo.Questoes)
            {
                RequisicaoEdicao.QuestoesFeitas = null;
                RequisicaoEdicao.QuestoesAcertadas = null;
            }
            return;
        }

        if (material.Tipo == TipoMaterialEstudo.Teoria)
        {
            RequisicaoEdicao.TipoAtividade = TipoAtividadeEstudo.Teoria;
            RequisicaoEdicao.QuestoesFeitas = null;
            RequisicaoEdicao.QuestoesAcertadas = null;
            RequisicaoEdicao.PaginaInicial ??= 0;
            if (!RequisicaoEdicao.PaginaFinal.HasValue || RequisicaoEdicao.PaginaFinal.Value > material.TotalUnidades)
            {
                RequisicaoEdicao.PaginaFinal = Math.Min(material.TotalUnidades, Math.Max(1, RequisicaoEdicao.PaginaInicial.Value));
            }
        }
        else
        {
            RequisicaoEdicao.TipoAtividade = TipoAtividadeEstudo.Questoes;
            RequisicaoEdicao.PaginaInicial = null;
            RequisicaoEdicao.PaginaFinal = null;
        }
    }

    private async Task SalvarEdicaoAsync()
    {
        LimparAlertas();
        Processando = true;

        try
        {
            await Service.EditarSessaoAsync(RequisicaoEdicao);
            ExibirFormularioEdicao = false;
            EditandoSessaoMaterialRemovido = false;
            OpcoesEdicao = null;
            await CarregarHistoricoAsync();
            MensagemSucesso = "Sessão atualizada com sucesso. O progresso dos materiais e do edital foi recalculado.";
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível salvar as alterações da sessão.";
        }
        finally
        {
            Processando = false;
        }
    }

    private void SolicitarExclusao(int sessaoId)
    {
        LimparAlertas();
        ExibirFormularioEdicao = false;
        SessaoParaExcluirId = sessaoId;
    }

    private void CancelarExclusao() => SessaoParaExcluirId = null;

    private async Task ConfirmarExclusaoAsync(int sessaoId)
    {
        LimparAlertas();
        Processando = true;

        try
        {
            await Service.ExcluirSessaoAsync(sessaoId);
            SessaoParaExcluirId = null;
            OpcoesEdicao = null;
            await CarregarHistoricoAsync();
            MensagemSucesso = "Sessão excluída com sucesso. As métricas foram recalculadas.";
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível excluir a sessão agora. Tente novamente.";
        }
        finally
        {
            Processando = false;
        }
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemSucesso = null;
    }

    private static string FormatarTipoAtividade(TipoAtividadeEstudo tipo) =>
        tipo switch
        {
            TipoAtividadeEstudo.Teoria => "Teoria",
            TipoAtividadeEstudo.Questoes => "Questões",
            TipoAtividadeEstudo.Revisao => "Revisão",
            TipoAtividadeEstudo.LeiSeca => "Lei Seca",
            _ => tipo.ToString()
        };

    private static string ObterClasseBadgeAtividade(TipoAtividadeEstudo tipo) =>
        tipo switch
        {
            TipoAtividadeEstudo.Teoria => "text-bg-primary",
            TipoAtividadeEstudo.Questoes => "text-bg-info",
            TipoAtividadeEstudo.Revisao => "text-bg-warning",
            TipoAtividadeEstudo.LeiSeca => "text-bg-secondary",
            _ => "text-bg-secondary"
        };

    private static string FormatarRotuloMaterial(MaterialEstudoResponse material)
    {
        var prefixo = material.Tipo == TipoMaterialEstudo.Teoria ? "[Teoria]" : "[Questões]";
        var detalhe = material.Tipo == TipoMaterialEstudo.Teoria
            ? $"{material.TotalUnidades} pág./aulas"
            : $"meta {material.TotalUnidades} q.";
        return $"{prefixo} {material.Nome} ({detalhe})";
    }

    private static string FormatarTempo(int minutos)
    {
        if (minutos <= 0)
        {
            return "0 min";
        }

        var horas = minutos / 60;
        var resto = minutos % 60;

        if (horas == 0)
        {
            return $"{resto} min";
        }

        return resto == 0 ? $"{horas}h" : $"{horas}h {resto:00}min";
    }
}
