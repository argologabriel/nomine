using System.Globalization;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Concursos.EditalVerticalizado;

public sealed class EditalVerticalizadoService(
    IEditalVerticalizadoRepository repository,
    IUsuarioAtualService usuarioAtualService) : IEditalVerticalizadoService
{
    private static readonly CompareInfo ComparadorPtBr = CultureInfo.GetCultureInfo("pt-BR").CompareInfo;

    public async Task<EditalVerticalizadoResponse?> ObterEditalAtivoAsync(
        string? termoBusca = null,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var brutos = await repository.ObterDadosEditalAtivoAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            return null;
        }

        var resumosPorMaterial = brutos.ResumosSessoes
            .Where(r => r.MaterialEstudoId.HasValue)
            .GroupBy(r => r.MaterialEstudoId!.Value)
            .ToDictionary(
                g => g.Key,
                g => new ResumoSessoesMaterialBruto(
                    g.Key,
                    g.Sum(x => x.TempoEstudadoMinutos),
                    g.Max(x => x.MaiorPaginaFinal),
                    g.Sum(x => x.QuestoesFeitas),
                    g.Sum(x => x.QuestoesAcertadas)));

        var sessoesPorTopico = brutos.ResumosSessoes
            .GroupBy(r => r.TopicoId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var materiaisPorTopico = brutos.Materiais
            .GroupBy(m => m.TopicoId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<MaterialEstudoResponse>)g
                    .Select(m => CalculadorMetricasEstudo.CalcularMaterial(
                        m,
                        resumosPorMaterial.TryGetValue(m.Id, out var resumo) ? resumo : null))
                    .ToList());

        var topicosRaizPorMateria = brutos.Topicos
            .Where(t => !t.TopicoPaiId.HasValue)
            .GroupBy(t => t.MateriaId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var subtopicosPorPai = brutos.Topicos
            .Where(t => t.TopicoPaiId.HasValue)
            .GroupBy(t => t.TopicoPaiId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var materiasCompletas = new List<MateriaEditalResponse>(brutos.Materias.Count);
        var metricasMaterias = new List<MetricasConsolidadas>(brutos.Materias.Count);

        foreach (var materia in brutos.Materias)
        {
            var topicosRaiz = topicosRaizPorMateria.TryGetValue(materia.Id, out var listaRaiz)
                ? listaRaiz
                : [];

            var topicosResp = new List<TopicoEditalResponse>(topicosRaiz.Count);
            var metricasTopicos = new List<MetricasConsolidadas>(topicosRaiz.Count);

            foreach (var raiz in topicosRaiz)
            {
                var filhosBrutos = subtopicosPorPai.TryGetValue(raiz.Id, out var listaFilhos)
                    ? listaFilhos
                    : [];

                if (filhosBrutos.Count > 0)
                {
                    var subtopicosResp = new List<TopicoEditalResponse>(filhosBrutos.Count);
                    var metricasSubtopicos = new List<MetricasConsolidadas>(filhosBrutos.Count);

                    foreach (var sub in filhosBrutos)
                    {
                        var sessoesSub = sessoesPorTopico.TryGetValue(sub.Id, out var ls) ? ls : [];
                        var materiaisSub = materiaisPorTopico.TryGetValue(sub.Id, out var lm) ? lm : [];
                        var metricasSub = CalculadorMetricasEstudo.CalcularNoFolha(sessoesSub, materiaisSub);

                        metricasSubtopicos.Add(metricasSub);
                        subtopicosResp.Add(new TopicoEditalResponse(
                            sub.Id,
                            sub.MateriaId,
                            sub.TopicoPaiId,
                            sub.Titulo,
                            sub.Ordem,
                            EhNoFolha: true,
                            PossuiSessoesOuMateriais: materiaisSub.Count > 0 || sessoesSub.Count > 0,
                            ParaResposta(metricasSub),
                            materiaisSub,
                            []));
                    }

                    var metricasPai = CalculadorMetricasEstudo.Agregar(metricasSubtopicos);
                    metricasTopicos.Add(metricasPai);

                    topicosResp.Add(new TopicoEditalResponse(
                        raiz.Id,
                        raiz.MateriaId,
                        null,
                        raiz.Titulo,
                        raiz.Ordem,
                        EhNoFolha: false,
                        PossuiSessoesOuMateriais: false,
                        ParaResposta(metricasPai),
                        [],
                        subtopicosResp));
                }
                else
                {
                    var sessoesRaiz = sessoesPorTopico.TryGetValue(raiz.Id, out var ls) ? ls : [];
                    var materiaisRaiz = materiaisPorTopico.TryGetValue(raiz.Id, out var lm) ? lm : [];
                    var metricasRaiz = CalculadorMetricasEstudo.CalcularNoFolha(sessoesRaiz, materiaisRaiz);

                    metricasTopicos.Add(metricasRaiz);
                    topicosResp.Add(new TopicoEditalResponse(
                        raiz.Id,
                        raiz.MateriaId,
                        null,
                        raiz.Titulo,
                        raiz.Ordem,
                        EhNoFolha: true,
                        PossuiSessoesOuMateriais: materiaisRaiz.Count > 0 || sessoesRaiz.Count > 0,
                        ParaResposta(metricasRaiz),
                        materiaisRaiz,
                        []));
                }
            }

            var metricasMateria = CalculadorMetricasEstudo.Agregar(metricasTopicos);
            metricasMaterias.Add(metricasMateria);

            materiasCompletas.Add(new MateriaEditalResponse(
                materia.Id,
                materia.Nome,
                materia.Sigla,
                materia.Peso,
                materia.Ordem,
                ParaResposta(metricasMateria),
                topicosResp));
        }

        var metricasGerais = CalculadorMetricasEstudo.Agregar(metricasMaterias);

        var termo = termoBusca?.Trim();
        var materiasFiltradas = string.IsNullOrWhiteSpace(termo)
            ? materiasCompletas
            : FiltrarArvore(materiasCompletas, termo);

        return new EditalVerticalizadoResponse(
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            brutos.Banca,
            brutos.DataProva,
            ParaResposta(metricasGerais),
            materiasFiltradas);
    }

    public async Task SalvarMateriaAsync(
        SalvarMateriaRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length < 2 || nome.Length > 120)
        {
            throw new RegraNegocioException("Informe o nome da matéria (entre 2 e 120 caracteres).");
        }

        var sigla = request.Sigla?.Trim().ToUpperInvariant() ?? string.Empty;
        if (sigla.Length < 1 || sigla.Length > 15)
        {
            throw new RegraNegocioException("Informe a sigla da matéria (entre 1 e 15 caracteres).");
        }

        if (request.Peso < 1 || request.Peso > 5)
        {
            throw new RegraNegocioException("O peso da matéria deve estar entre 1 e 5.");
        }

        if (request.Id.HasValue)
        {
            var atualizado = await repository.EditarMateriaAsync(
                usuarioId,
                request.Id.Value,
                nome,
                sigla,
                request.Peso,
                cancellationToken);

            if (!atualizado)
            {
                throw new RecursoNaoEncontradoException("Matéria não encontrada.");
            }
        }
        else
        {
            var criada = await repository.CriarMateriaNoConcursoAtivoAsync(
                usuarioId,
                nome,
                sigla,
                request.Peso,
                cancellationToken);

            if (!criada.HasValue)
            {
                throw new RegraNegocioException("Defina um concurso ativo antes de cadastrar matérias.");
            }
        }
    }

    public async Task ExcluirMateriaAsync(
        int materiaId,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var removida = await repository.ExcluirMateriaAsync(usuarioId, materiaId, cancellationToken);

        if (!removida)
        {
            throw new RecursoNaoEncontradoException("Matéria não encontrada.");
        }
    }

    public async Task SalvarTopicoAsync(
        SalvarTopicoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var titulo = request.Titulo?.Trim() ?? string.Empty;
        if (titulo.Length < 2 || titulo.Length > 200)
        {
            throw new RegraNegocioException("Informe o título do tópico (entre 2 e 200 caracteres).");
        }

        if (request.Id.HasValue)
        {
            var atualizado = await repository.EditarTopicoAsync(
                usuarioId,
                request.Id.Value,
                titulo,
                cancellationToken);

            if (!atualizado)
            {
                throw new RecursoNaoEncontradoException("Tópico não encontrado.");
            }

            return;
        }

        var materiaValida = await repository.MateriaPertenceAoUsuarioAsync(
            usuarioId,
            request.MateriaId,
            cancellationToken);

        if (!materiaValida)
        {
            throw new RecursoNaoEncontradoException("Matéria não encontrada.");
        }

        if (request.TopicoPaiId.HasValue)
        {
            var (encontrado, topicoPaiDoPaiId, possuiMateriaisOuSessoes) = await repository.ObterInfoTopicoPaiAsync(
                usuarioId,
                request.MateriaId,
                request.TopicoPaiId.Value,
                cancellationToken);

            if (!encontrado)
            {
                throw new RecursoNaoEncontradoException("Tópico pai não encontrado na matéria informada.");
            }

            if (topicoPaiDoPaiId.HasValue)
            {
                throw new RegraNegocioException(
                    "A hierarquia do edital permite no máximo 3 níveis (Matéria → Tópico → Subtópico).");
            }

            if (possuiMateriaisOuSessoes)
            {
                throw new RegraNegocioException(
                    "Não é possível criar subtópicos sob um tópico que já possui materiais ou sessões registradas diretamente.");
            }
        }

        await repository.CriarTopicoAsync(
            request.MateriaId,
            request.TopicoPaiId,
            titulo,
            cancellationToken);
    }

    public async Task ExcluirTopicoAsync(
        int topicoId,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var removido = await repository.ExcluirTopicoAsync(usuarioId, topicoId, cancellationToken);

        if (!removido)
        {
            throw new RecursoNaoEncontradoException("Tópico não encontrado.");
        }
    }

    private static MetricasNivelResponse ParaResposta(MetricasConsolidadas metricas) =>
        new(
            metricas.TempoEstudadoMinutos,
            metricas.QuestoesFeitas,
            metricas.TaxaAcertoPercentual,
            metricas.ConclusaoMateriaisPercentual);

    private static List<MateriaEditalResponse> FiltrarArvore(
        List<MateriaEditalResponse> materias,
        string termo)
    {
        var resultado = new List<MateriaEditalResponse>();

        foreach (var materia in materias)
        {
            if (Contem(materia.Nome, termo) || Contem(materia.Sigla, termo))
            {
                resultado.Add(materia);
                continue;
            }

            var topicosFiltrados = new List<TopicoEditalResponse>();

            foreach (var topico in materia.Topicos)
            {
                if (Contem(topico.Titulo, termo))
                {
                    topicosFiltrados.Add(topico);
                    continue;
                }

                var subtopicosFiltrados = topico.Subtopicos
                    .Where(s => Contem(s.Titulo, termo))
                    .ToList();

                if (subtopicosFiltrados.Count > 0)
                {
                    topicosFiltrados.Add(topico with { Subtopicos = subtopicosFiltrados });
                }
            }

            if (topicosFiltrados.Count > 0)
            {
                resultado.Add(materia with { Topicos = topicosFiltrados });
            }
        }

        return resultado;
    }

    private static bool Contem(string texto, string termo) =>
        ComparadorPtBr.IndexOf(
            texto,
            termo,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
