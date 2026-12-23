using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public partial class EditalVerticalizado : ComponentBase
{
    [Inject]
    private IEditalVerticalizadoService EditalService { get; set; } = default!;

    [Inject]
    private IGerenciarMateriaisService MateriaisService { get; set; } = default!;

    private EditalVerticalizadoResponse? Edital { get; set; }
    private SalvarMateriaRequest RequisicaoMateria { get; set; } = new();
    private SalvarTopicoRequest RequisicaoTopico { get; set; } = new();
    private SalvarMaterialRequest RequisicaoMaterial { get; set; } = new();

    private HashSet<int> MateriasExpandidas { get; } = [];
    private HashSet<int> TopicosExpandidos { get; } = [];
    private HashSet<int> NosMateriaisAbertos { get; } = [];

    private string TermoBusca { get; set; } = string.Empty;
    private string TermoBuscaAplicado { get; set; } = string.Empty;
    private bool Carregando { get; set; } = true;
    private bool Processando { get; set; }
    private bool ExibirFormularioMateria { get; set; }
    private bool ExibirFormularioTopico { get; set; }
    private bool ExibirFormularioMaterial { get; set; }
    private string TituloFormularioTopico { get; set; } = "Novo tópico";
    private string TituloFormularioMaterial { get; set; } = "Novo material";
    private int? MateriaParaExcluirId { get; set; }
    private int? TopicoParaExcluirId { get; set; }
    private int? MaterialParaExcluirId { get; set; }
    private string? MensagemSucesso { get; set; }
    private string? MensagemErro { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await CarregarEditalAsync(expandirTudoInicial: true);
    }

    private async Task CarregarEditalAsync(bool expandirTudoInicial = false)
    {
        Carregando = true;
        try
        {
            Edital = await EditalService.ObterEditalAtivoAsync(TermoBuscaAplicado);

            if (Edital is not null && (expandirTudoInicial || !string.IsNullOrWhiteSpace(TermoBuscaAplicado)))
            {
                ExpandirTudo();
            }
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

    private async Task AoDigitarBuscaAsync(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ExecutarBuscaAsync();
        }
    }

    private async Task ExecutarBuscaAsync()
    {
        LimparAlertas();
        TermoBuscaAplicado = TermoBusca.Trim();
        await CarregarEditalAsync();
    }

    private async Task LimparBuscaAsync()
    {
        LimparAlertas();
        TermoBusca = string.Empty;
        TermoBuscaAplicado = string.Empty;
        await CarregarEditalAsync();
    }

    private void AlternarMateria(int materiaId)
    {
        if (!MateriasExpandidas.Add(materiaId))
        {
            MateriasExpandidas.Remove(materiaId);
        }
    }

    private void AlternarTopico(int topicoId)
    {
        if (!TopicosExpandidos.Add(topicoId))
        {
            TopicosExpandidos.Remove(topicoId);
        }
    }

    private void AlternarMateriaisNo(int topicoId)
    {
        if (!NosMateriaisAbertos.Add(topicoId))
        {
            NosMateriaisAbertos.Remove(topicoId);
        }
    }

    private void ExpandirTudo()
    {
        if (Edital is null)
        {
            return;
        }

        foreach (var materia in Edital.Materias)
        {
            MateriasExpandidas.Add(materia.Id);
            foreach (var topico in materia.Topicos)
            {
                if (topico.Subtopicos.Count > 0)
                {
                    TopicosExpandidos.Add(topico.Id);
                }
            }
        }
    }

    private void RecolherTudo()
    {
        MateriasExpandidas.Clear();
        TopicosExpandidos.Clear();
        NosMateriaisAbertos.Clear();
    }

    private void AbrirNovaMateria()
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioTopico = false;
        ExibirFormularioMaterial = false;
        RequisicaoMateria = new SalvarMateriaRequest { Peso = 3 };
        ExibirFormularioMateria = true;
    }

    private void AbrirEditarMateria(MateriaEditalResponse materia)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioTopico = false;
        ExibirFormularioMaterial = false;
        RequisicaoMateria = new SalvarMateriaRequest
        {
            Id = materia.Id,
            Nome = materia.Nome,
            Sigla = materia.Sigla,
            Peso = materia.Peso
        };
        ExibirFormularioMateria = true;
    }

    private void AbrirNovoTopico(MateriaEditalResponse materia)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioMateria = false;
        ExibirFormularioMaterial = false;
        TituloFormularioTopico = $"Novo tópico em {materia.Nome}";
        RequisicaoTopico = new SalvarTopicoRequest
        {
            MateriaId = materia.Id,
            TopicoPaiId = null
        };
        ExibirFormularioTopico = true;
        MateriasExpandidas.Add(materia.Id);
    }

    private void AbrirNovoSubtopico(MateriaEditalResponse materia, TopicoEditalResponse topicoPai)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioMateria = false;
        ExibirFormularioMaterial = false;
        TituloFormularioTopico = $"Novo subtópico em \"{topicoPai.Titulo}\"";
        RequisicaoTopico = new SalvarTopicoRequest
        {
            MateriaId = materia.Id,
            TopicoPaiId = topicoPai.Id
        };
        ExibirFormularioTopico = true;
        MateriasExpandidas.Add(materia.Id);
        TopicosExpandidos.Add(topicoPai.Id);
    }

    private void AbrirEditarTopico(TopicoEditalResponse topico)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioMateria = false;
        ExibirFormularioMaterial = false;
        TituloFormularioTopico = topico.TopicoPaiId.HasValue ? "Editar subtópico" : "Editar tópico";
        RequisicaoTopico = new SalvarTopicoRequest
        {
            Id = topico.Id,
            MateriaId = topico.MateriaId,
            TopicoPaiId = topico.TopicoPaiId,
            Titulo = topico.Titulo
        };
        ExibirFormularioTopico = true;
    }

    private void AbrirNovoMaterial(TopicoEditalResponse noFolha)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioMateria = false;
        ExibirFormularioTopico = false;
        TituloFormularioMaterial = $"Novo material em \"{noFolha.Titulo}\"";
        RequisicaoMaterial = new SalvarMaterialRequest
        {
            TopicoId = noFolha.Id,
            Tipo = TipoMaterialEstudo.Teoria,
            TotalUnidades = 30
        };
        ExibirFormularioMaterial = true;
        NosMateriaisAbertos.Add(noFolha.Id);
    }

    private void AbrirEditarMaterial(TopicoEditalResponse noFolha, MaterialEstudoResponse material)
    {
        LimparAlertas();
        CancelarExclusoes();
        ExibirFormularioMateria = false;
        ExibirFormularioTopico = false;
        TituloFormularioMaterial = $"Editar material em \"{noFolha.Titulo}\"";
        RequisicaoMaterial = new SalvarMaterialRequest
        {
            Id = material.Id,
            TopicoId = noFolha.Id,
            Tipo = material.Tipo,
            Nome = material.Nome,
            TotalUnidades = material.TotalUnidades,
            UrlExterna = material.UrlExterna
        };
        ExibirFormularioMaterial = true;
        NosMateriaisAbertos.Add(noFolha.Id);
    }

    private void FecharFormularios()
    {
        ExibirFormularioMateria = false;
        ExibirFormularioTopico = false;
        ExibirFormularioMaterial = false;
    }

    private async Task SalvarMateriaAsync()
    {
        LimparAlertas();
        Processando = true;
        var eraEdicao = RequisicaoMateria.Id.HasValue;

        try
        {
            await EditalService.SalvarMateriaAsync(RequisicaoMateria);
            ExibirFormularioMateria = false;
            await CarregarEditalAsync();
            MensagemSucesso = eraEdicao ? "Matéria atualizada com sucesso." : "Matéria adicionada com sucesso.";
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }
    }

    private async Task SalvarTopicoAsync()
    {
        LimparAlertas();
        Processando = true;
        var eraEdicao = RequisicaoTopico.Id.HasValue;
        var ehSubtopico = RequisicaoTopico.TopicoPaiId.HasValue;

        try
        {
            await EditalService.SalvarTopicoAsync(RequisicaoTopico);
            ExibirFormularioTopico = false;
            await CarregarEditalAsync();
            MensagemSucesso = eraEdicao
                ? (ehSubtopico ? "Subtópico atualizado com sucesso." : "Tópico atualizado com sucesso.")
                : (ehSubtopico ? "Subtópico adicionado com sucesso." : "Tópico adicionado com sucesso.");
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }
    }

    private async Task SalvarMaterialAsync()
    {
        LimparAlertas();
        Processando = true;
        var eraEdicao = RequisicaoMaterial.Id.HasValue;
        var topicoId = RequisicaoMaterial.TopicoId;

        try
        {
            await MateriaisService.SalvarMaterialAsync(RequisicaoMaterial);
            ExibirFormularioMaterial = false;
            NosMateriaisAbertos.Add(topicoId);
            await CarregarEditalAsync();
            MensagemSucesso = eraEdicao ? "Material atualizado com sucesso." : "Material adicionado com sucesso.";
        }
        catch (Exception ex) when (ex is RegraNegocioException or RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }
    }

    private void SolicitarExclusaoMateria(int materiaId)
    {
        LimparAlertas();
        TopicoParaExcluirId = null;
        MaterialParaExcluirId = null;
        MateriaParaExcluirId = materiaId;
    }

    private void SolicitarExclusaoTopico(int topicoId)
    {
        LimparAlertas();
        MateriaParaExcluirId = null;
        MaterialParaExcluirId = null;
        TopicoParaExcluirId = topicoId;
    }

    private void SolicitarExclusaoMaterial(int materialId)
    {
        LimparAlertas();
        MateriaParaExcluirId = null;
        TopicoParaExcluirId = null;
        MaterialParaExcluirId = materialId;
    }

    private void CancelarExclusoes()
    {
        MateriaParaExcluirId = null;
        TopicoParaExcluirId = null;
        MaterialParaExcluirId = null;
    }

    private async Task ConfirmarExclusaoMateriaAsync(int materiaId)
    {
        LimparAlertas();
        Processando = true;

        try
        {
            await EditalService.ExcluirMateriaAsync(materiaId);
            MateriaParaExcluirId = null;
            await CarregarEditalAsync();
            MensagemSucesso = "Matéria excluída com sucesso.";
        }
        catch (Exception ex) when (ex is RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }
    }

    private async Task ConfirmarExclusaoTopicoAsync(int topicoId)
    {
        LimparAlertas();
        Processando = true;

        try
        {
            await EditalService.ExcluirTopicoAsync(topicoId);
            TopicoParaExcluirId = null;
            NosMateriaisAbertos.Remove(topicoId);
            await CarregarEditalAsync();
            MensagemSucesso = "Item excluído com sucesso.";
        }
        catch (Exception ex) when (ex is RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Processando = false;
        }
    }

    private async Task ConfirmarExclusaoMaterialAsync(int materialId)
    {
        LimparAlertas();
        Processando = true;

        try
        {
            await MateriaisService.ExcluirMaterialAsync(materialId);
            MaterialParaExcluirId = null;
            await CarregarEditalAsync();
            MensagemSucesso = "Material excluído com sucesso.";
        }
        catch (Exception ex) when (ex is RecursoNaoEncontradoException or AcessoNegadoException)
        {
            MensagemErro = ex.Message;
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

    private static string FormatarResumoMaterial(MaterialEstudoResponse material)
    {
        if (material.Tipo == TipoMaterialEstudo.Teoria)
        {
            return $"{material.UnidadesConcluidas} de {material.TotalUnidades} páginas/aulas ({material.PercentualConclusao:0.#}%)";
        }

        return $"{material.UnidadesConcluidas} de {material.TotalUnidades} questões ({material.PercentualConclusao:0.#}% concluído • {material.TaxaAcertoPercentual:0.#}% de acerto)";
    }

    private static string FormatarTempo(int minutos)
    {
        if (minutos <= 0)
        {
            return "0h";
        }

        var horas = minutos / 60;
        var resto = minutos % 60;
        return resto == 0 ? $"{horas}h" : $"{horas}h{resto:00}";
    }
}
