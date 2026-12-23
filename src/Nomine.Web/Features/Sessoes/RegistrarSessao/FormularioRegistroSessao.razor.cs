using Microsoft.AspNetCore.Components;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public partial class FormularioRegistroSessao : ComponentBase
{
    private static readonly TipoAtividadeEstudo[] TiposAtividadeDisponiveis =
    [
        TipoAtividadeEstudo.Teoria,
        TipoAtividadeEstudo.Questoes,
        TipoAtividadeEstudo.Revisao,
        TipoAtividadeEstudo.LeiSeca
    ];

    [Inject]
    private IRegistrarSessaoService Service { get; set; } = default!;

    [Parameter]
    public OpcoesRegistroSessaoResponse? Opcoes { get; set; }

    [Parameter]
    public int? MateriaFixaId { get; set; }

    [Parameter]
    public int? TopicoFixoId { get; set; }

    [Parameter]
    public int? MateriaInicialId { get; set; }

    [Parameter]
    public int? TopicoInicialId { get; set; }

    [Parameter]
    public int? MaterialInicialId { get; set; }

    [Parameter]
    public int? BlocoCicloIdParaConcluir { get; set; }

    [Parameter]
    public bool ExibirOpcaoConcluirBloco { get; set; }

    [Parameter]
    public int? TempoCronometradoMinutos { get; set; }

    [Parameter]
    public int VersaoTempoCronometrado { get; set; }

    [Parameter]
    public EventCallback<RegistrarSessaoResponse> AoRegistrar { get; set; }

    private OpcoesRegistroSessaoResponse? _opcoesInternas;
    private OpcoesRegistroSessaoResponse? OpcoesEfetivas => Opcoes ?? _opcoesInternas;

    private RegistrarSessaoRequest Requisicao { get; set; } = new();
    private bool Salvando { get; set; }
    private string? MensagemErro { get; set; }
    private string? MensagemAviso { get; set; }
    private string? MensagemSucesso { get; set; }

    private bool _selecaoInicialAplicada;
    private int? _ultimoTopicoFixoId;
    private int? _ultimoMaterialInicialId;
    private int? _ultimoBlocoCicloId;
    private int _ultimaVersaoTempo;

    private bool UsandoContextoFixo => MateriaFixaId.HasValue && TopicoFixoId.HasValue;

    private string HojeIso => DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd");

    private IReadOnlyList<MateriaOpcaoRegistroResponse> MateriasComTopicos =>
        OpcoesEfetivas?.Materias.Where(m => m.TopicosFolha.Count > 0).ToList() ?? [];

    private IReadOnlyList<TopicoFolhaOpcaoResponse> TopicosFolhaMateriaAtual =>
        MateriasComTopicos.FirstOrDefault(m => m.Id == Requisicao.MateriaId)?.TopicosFolha ?? [];

    private TopicoFolhaOpcaoResponse? TopicoAtual =>
        TopicosFolhaMateriaAtual.FirstOrDefault(t => t.Id == Requisicao.TopicoId);

    private IReadOnlyList<MaterialEstudoResponse> MateriaisTopicoAtual =>
        TopicoAtual?.Materiais ?? [];

    private MaterialEstudoResponse? MaterialSelecionado =>
        Requisicao.MaterialEstudoId.HasValue
            ? MateriaisTopicoAtual.FirstOrDefault(m => m.Id == Requisicao.MaterialEstudoId.Value)
            : null;

    private bool ExibirCamposQuestoes =>
        MaterialSelecionado?.Tipo == TipoMaterialEstudo.CadernoQuestoes
        || (MaterialSelecionado is null && Requisicao.TipoAtividade == TipoAtividadeEstudo.Questoes);

    protected override async Task OnInitializedAsync()
    {
        if (Opcoes is null)
        {
            await CarregarOpcoesInternasAsync();
        }
    }

    protected override void OnParametersSet()
    {
        if (OpcoesEfetivas is null || !OpcoesEfetivas.PossuiTopicosFolha)
        {
            return;
        }

        if (UsandoContextoFixo)
        {
            var contextoMudou = !_selecaoInicialAplicada
                || _ultimoTopicoFixoId != TopicoFixoId
                || _ultimoMaterialInicialId != MaterialInicialId
                || _ultimoBlocoCicloId != BlocoCicloIdParaConcluir;

            if (contextoMudou)
            {
                _selecaoInicialAplicada = true;
                _ultimoTopicoFixoId = TopicoFixoId;
                _ultimoMaterialInicialId = MaterialInicialId;
                _ultimoBlocoCicloId = BlocoCicloIdParaConcluir;

                AplicarSelecao(
                    MateriaFixaId!.Value,
                    TopicoFixoId!.Value,
                    MaterialInicialId);

                Requisicao.BlocoCicloIdParaConcluir = BlocoCicloIdParaConcluir;
                Requisicao.ConcluirBlocoCiclo = ExibirOpcaoConcluirBloco && BlocoCicloIdParaConcluir.HasValue;
            }
            else
            {
                GarantirSelecaoConsistente();
            }
        }
        else if (!_selecaoInicialAplicada)
        {
            _selecaoInicialAplicada = true;
            AplicarSelecaoInicialLivre();
        }
        else
        {
            GarantirSelecaoConsistente();
        }

        if (VersaoTempoCronometrado > _ultimaVersaoTempo && TempoCronometradoMinutos.HasValue && TempoCronometradoMinutos.Value > 0)
        {
            _ultimaVersaoTempo = VersaoTempoCronometrado;
            Requisicao.DuracaoMinutos = Math.Clamp(TempoCronometradoMinutos.Value, 1, 1440);
            MensagemSucesso = $"Tempo do cronômetro aplicado ({Requisicao.DuracaoMinutos} min). Você pode ajustá-lo antes de salvar.";
            MensagemErro = null;
        }
    }

    private async Task CarregarOpcoesInternasAsync()
    {
        try
        {
            _opcoesInternas = await Service.ObterOpcoesAsync();
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException)
        {
            MensagemErro = ex.Message;
        }
    }

    private void AplicarSelecaoInicialLivre()
    {
        var materias = MateriasComTopicos;
        if (materias.Count == 0)
        {
            return;
        }

        int? materiaId = MateriaInicialId;
        int? topicoId = TopicoInicialId;
        int? materialId = MaterialInicialId;

        if (materialId.HasValue && (!topicoId.HasValue || !materiaId.HasValue))
        {
            foreach (var mat in materias)
            {
                var topicoDoMaterial = mat.TopicosFolha.FirstOrDefault(
                    t => t.Materiais.Any(m => m.Id == materialId.Value));
                if (topicoDoMaterial is not null)
                {
                    materiaId = mat.Id;
                    topicoId = topicoDoMaterial.Id;
                    break;
                }
            }
        }

        if (topicoId.HasValue && !materiaId.HasValue)
        {
            var materiaDoTopico = materias.FirstOrDefault(m => m.TopicosFolha.Any(t => t.Id == topicoId.Value));
            if (materiaDoTopico is not null)
            {
                materiaId = materiaDoTopico.Id;
            }
        }

        var materiaEscolhida = materias.FirstOrDefault(m => m.Id == materiaId) ?? materias[0];
        var topicoEscolhido = materiaEscolhida.TopicosFolha.FirstOrDefault(t => t.Id == topicoId)
            ?? materiaEscolhida.TopicosFolha[0];

        var materialEscolhido = materialId.HasValue
            && topicoEscolhido.Materiais.Any(m => m.Id == materialId.Value)
            ? materialId
            : topicoEscolhido.Materiais.FirstOrDefault(m => !m.Concluido)?.Id
              ?? topicoEscolhido.Materiais.FirstOrDefault()?.Id;

        AplicarSelecao(materiaEscolhida.Id, topicoEscolhido.Id, materialEscolhido);
    }

    private void GarantirSelecaoConsistente()
    {
        var materias = MateriasComTopicos;
        if (materias.Count == 0)
        {
            return;
        }

        var materia = materias.FirstOrDefault(m => m.Id == Requisicao.MateriaId) ?? materias[0];
        var topico = materia.TopicosFolha.FirstOrDefault(t => t.Id == Requisicao.TopicoId)
            ?? materia.TopicosFolha[0];

        int? materialId = Requisicao.MaterialEstudoId.HasValue
            && topico.Materiais.Any(m => m.Id == Requisicao.MaterialEstudoId.Value)
            ? Requisicao.MaterialEstudoId
            : null;

        Requisicao.MateriaId = materia.Id;
        Requisicao.TopicoId = topico.Id;
        Requisicao.MaterialEstudoId = materialId;
        PrepararCamposParaMaterialAtual(manterSeMesmoMaterial: true);
    }

    private void AplicarSelecao(int materiaId, int topicoId, int? materialId)
    {
        Requisicao.MateriaId = materiaId;
        Requisicao.TopicoId = topicoId;

        var topico = TopicosFolhaMateriaAtual.FirstOrDefault(t => t.Id == topicoId);
        if (topico is not null && materialId.HasValue && topico.Materiais.Any(m => m.Id == materialId.Value))
        {
            Requisicao.MaterialEstudoId = materialId;
        }
        else if (topico is not null && topico.Materiais.Count > 0 && !materialId.HasValue)
        {
            Requisicao.MaterialEstudoId = topico.Materiais.FirstOrDefault(m => !m.Concluido)?.Id
                ?? topico.Materiais[0].Id;
        }
        else
        {
            Requisicao.MaterialEstudoId = null;
        }

        PrepararCamposParaMaterialAtual(manterSeMesmoMaterial: false);
    }

    private void AoAlterarMateria(ChangeEventArgs args)
    {
        if (!int.TryParse(args.Value?.ToString(), out var materiaId))
        {
            return;
        }

        var materia = MateriasComTopicos.FirstOrDefault(m => m.Id == materiaId);
        if (materia is null || materia.TopicosFolha.Count == 0)
        {
            return;
        }

        var primeiroTopico = materia.TopicosFolha[0];
        var materialSugerido = primeiroTopico.Materiais.FirstOrDefault(m => !m.Concluido)?.Id
            ?? primeiroTopico.Materiais.FirstOrDefault()?.Id;

        AplicarSelecao(materia.Id, primeiroTopico.Id, materialSugerido);
        LimparAlertas();
    }

    private void AoAlterarTopico(ChangeEventArgs args)
    {
        if (!int.TryParse(args.Value?.ToString(), out var topicoId))
        {
            return;
        }

        var topico = TopicosFolhaMateriaAtual.FirstOrDefault(t => t.Id == topicoId);
        if (topico is null)
        {
            return;
        }

        var materialSugerido = topico.Materiais.FirstOrDefault(m => !m.Concluido)?.Id
            ?? topico.Materiais.FirstOrDefault()?.Id;

        AplicarSelecao(Requisicao.MateriaId, topico.Id, materialSugerido);
        LimparAlertas();
    }

    private void AoAlterarMaterial(ChangeEventArgs args)
    {
        var valor = args.Value?.ToString();
        Requisicao.MaterialEstudoId = int.TryParse(valor, out var materialId)
            ? materialId
            : null;

        PrepararCamposParaMaterialAtual(manterSeMesmoMaterial: false);
        LimparAlertas();
    }

    private void SelecionarTipoAtividade(TipoAtividadeEstudo tipo)
    {
        Requisicao.TipoAtividade = tipo;
        if (tipo != TipoAtividadeEstudo.Questoes)
        {
            Requisicao.QuestoesFeitas = null;
            Requisicao.QuestoesAcertadas = null;
        }
    }

    private void PrepararCamposParaMaterialAtual(bool manterSeMesmoMaterial)
    {
        var material = MaterialSelecionado;
        if (material is null)
        {
            Requisicao.PaginaInicial = null;
            Requisicao.PaginaFinal = null;
            if (!manterSeMesmoMaterial)
            {
                Requisicao.QuestoesFeitas = null;
                Requisicao.QuestoesAcertadas = null;
            }
            return;
        }

        if (material.Tipo == TipoMaterialEstudo.Teoria)
        {
            Requisicao.TipoAtividade = TipoAtividadeEstudo.Teoria;
            Requisicao.QuestoesFeitas = null;
            Requisicao.QuestoesAcertadas = null;
            Requisicao.PaginaInicial = material.UnidadesConcluidas;
            if (!manterSeMesmoMaterial || !Requisicao.PaginaFinal.HasValue || Requisicao.PaginaFinal.Value < material.UnidadesConcluidas)
            {
                Requisicao.PaginaFinal = material.UnidadesConcluidas < material.TotalUnidades
                    ? Math.Min(material.TotalUnidades, material.UnidadesConcluidas + 1)
                    : material.TotalUnidades;
            }
        }
        else
        {
            Requisicao.TipoAtividade = TipoAtividadeEstudo.Questoes;
            Requisicao.PaginaInicial = null;
            Requisicao.PaginaFinal = null;
            if (!manterSeMesmoMaterial)
            {
                Requisicao.QuestoesFeitas = null;
                Requisicao.QuestoesAcertadas = null;
            }
        }
    }

    private async Task SalvarAsync()
    {
        LimparAlertas();
        Salvando = true;

        try
        {
            Requisicao.BlocoCicloIdParaConcluir = ExibirOpcaoConcluirBloco ? BlocoCicloIdParaConcluir : null;
            if (!ExibirOpcaoConcluirBloco)
            {
                Requisicao.ConcluirBlocoCiclo = false;
            }

            var resposta = await Service.RegistrarAsync(Requisicao);

            if (!string.IsNullOrWhiteSpace(resposta.AvisoCiclo))
            {
                MensagemAviso = resposta.AvisoCiclo;
            }
            else if (resposta.MaterialAtualizado is not null)
            {
                var mat = resposta.MaterialAtualizado;
                MensagemSucesso = mat.Tipo == TipoMaterialEstudo.Teoria
                    ? $"Sessão registrada! {mat.Nome}: {mat.UnidadesConcluidas} de {mat.TotalUnidades} páginas/aulas ({mat.PercentualConclusao:0.#}%)."
                    : $"Sessão registrada! {mat.Nome}: {mat.UnidadesConcluidas} de {mat.TotalUnidades} questões ({mat.TaxaAcertoPercentual:0.#}% de acerto).";
            }
            else
            {
                MensagemSucesso = "Sessão de estudo registrada com sucesso.";
            }

            if (Opcoes is null)
            {
                await CarregarOpcoesInternasAsync();
                GarantirSelecaoConsistente();
            }

            if (Requisicao.MaterialEstudoId.HasValue && MaterialSelecionado?.Tipo == TipoMaterialEstudo.CadernoQuestoes)
            {
                Requisicao.QuestoesFeitas = null;
                Requisicao.QuestoesAcertadas = null;
            }
            else if (!Requisicao.MaterialEstudoId.HasValue && Requisicao.TipoAtividade == TipoAtividadeEstudo.Questoes)
            {
                Requisicao.QuestoesFeitas = null;
                Requisicao.QuestoesAcertadas = null;
            }

            if (AoRegistrar.HasDelegate)
            {
                await AoRegistrar.InvokeAsync(resposta);
            }
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        catch
        {
            MensagemErro = "Não foi possível registrar a sessão agora. Tente novamente.";
        }
        finally
        {
            Salvando = false;
        }
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemAviso = null;
        MensagemSucesso = null;
    }

    private static string FormatarRotuloMaterial(MaterialEstudoResponse material)
    {
        var prefixo = material.Tipo == TipoMaterialEstudo.Teoria ? "[Teoria]" : "[Questões]";
        var progresso = material.Tipo == TipoMaterialEstudo.Teoria
            ? $"{material.UnidadesConcluidas}/{material.TotalUnidades} pág."
            : $"{material.UnidadesConcluidas}/{material.TotalUnidades} q.";
        return $"{prefixo} {material.Nome} ({progresso} — {material.PercentualConclusao:0.#}%)";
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
}
