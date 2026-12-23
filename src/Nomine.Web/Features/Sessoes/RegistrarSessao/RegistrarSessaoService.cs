using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Ciclo.RotacaoGuiada;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public sealed class RegistrarSessaoService(
    IRegistrarSessaoRepository repository,
    IRotacaoGuiadaService rotacaoGuiadaService,
    IUsuarioAtualService usuarioAtualService) : IRegistrarSessaoService
{
    public async Task<OpcoesRegistroSessaoResponse> ObterOpcoesAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var brutos = await repository.ObterDadosOpcoesConcursoAtivoAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            return new OpcoesRegistroSessaoResponse(
                PossuiConcursoAtivo: false,
                ConcursoId: null,
                NomeConcurso: null,
                CargoOrgao: null,
                Materias: []);
        }

        var mapaResumos = brutos.ResumosMateriais.ToDictionary(r => r.MaterialEstudoId);
        var materiaisPorTopico = brutos.Materiais
            .GroupBy(m => m.TopicoId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<MaterialEstudoResponse>)g
                    .Select(m => CalculadorMetricasEstudo.CalcularMaterial(
                        m,
                        mapaResumos.TryGetValue(m.Id, out var resumo) ? resumo : null))
                    .ToList());

        var raizesPorMateria = brutos.Topicos
            .Where(t => !t.TopicoPaiId.HasValue)
            .GroupBy(t => t.MateriaId)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.Ordem).ThenBy(t => t.Id).ToList());

        var filhosPorPai = brutos.Topicos
            .Where(t => t.TopicoPaiId.HasValue)
            .GroupBy(t => t.TopicoPaiId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.Ordem).ThenBy(t => t.Id).ToList());

        var materiasResp = new List<MateriaOpcaoRegistroResponse>(brutos.Materias.Count);

        foreach (var materia in brutos.Materias)
        {
            var topicosFolha = new List<TopicoFolhaOpcaoResponse>();
            var raizes = raizesPorMateria.TryGetValue(materia.Id, out var listaRaizes)
                ? listaRaizes
                : [];

            foreach (var raiz in raizes)
            {
                if (filhosPorPai.TryGetValue(raiz.Id, out var subtopicos) && subtopicos.Count > 0)
                {
                    foreach (var sub in subtopicos)
                    {
                        var mats = materiaisPorTopico.TryGetValue(sub.Id, out var listaMats) ? listaMats : [];
                        topicosFolha.Add(new TopicoFolhaOpcaoResponse(
                            sub.Id,
                            materia.Id,
                            raiz.Id,
                            raiz.Titulo,
                            sub.Titulo,
                            $"{raiz.Titulo} › {sub.Titulo}",
                            mats));
                    }
                }
                else
                {
                    var mats = materiaisPorTopico.TryGetValue(raiz.Id, out var listaMats) ? listaMats : [];
                    topicosFolha.Add(new TopicoFolhaOpcaoResponse(
                        raiz.Id,
                        materia.Id,
                        null,
                        null,
                        raiz.Titulo,
                        raiz.Titulo,
                        mats));
                }
            }

            materiasResp.Add(new MateriaOpcaoRegistroResponse(
                materia.Id,
                materia.Nome,
                materia.Sigla,
                topicosFolha));
        }

        return new OpcoesRegistroSessaoResponse(
            PossuiConcursoAtivo: true,
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            materiasResp);
    }

    public async Task<RegistrarSessaoResponse> RegistrarAsync(
        RegistrarSessaoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.DuracaoMinutos <= 0 || request.DuracaoMinutos > 1440)
        {
            throw new RegraNegocioException("Informe o tempo gasto em minutos (entre 1 e 1440).");
        }

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        if (request.DataSessao > hoje)
        {
            throw new RegraNegocioException("A data da sessão não pode ser futura.");
        }

        if (request.TopicoId <= 0)
        {
            throw new RegraNegocioException("Selecione um tópico folha válido.");
        }

        var contexto = await repository.ObterContextoValidacaoAsync(
            usuarioId,
            request.TopicoId,
            request.MaterialEstudoId,
            cancellationToken);

        if (!contexto.ConcursoAtivoId.HasValue)
        {
            throw new RegraNegocioException("Defina um concurso ativo antes de registrar uma sessão de estudo.");
        }

        if (!contexto.TopicoEncontrado)
        {
            throw new RecursoNaoEncontradoException("Tópico não encontrado no concurso ativo.");
        }

        if (contexto.TopicoPossuiSubtopicos)
        {
            throw new RegraNegocioException(
                "Sessões de estudo devem ser registradas em nós folha (subtópicos ou tópicos sem subtópicos).");
        }

        if (request.MaterialEstudoId.HasValue && contexto.Material is null)
        {
            throw new RecursoNaoEncontradoException("Material não encontrado para o tópico selecionado.");
        }

        TipoAtividadeEstudo tipoAtividade;
        int? paginaInicial = null;
        int? paginaFinal = null;
        int? questoesFeitas = null;
        int? questoesAcertadas = null;

        if (contexto.Material is not null)
        {
            if (contexto.Material.Tipo == TipoMaterialEstudo.Teoria)
            {
                tipoAtividade = TipoAtividadeEstudo.Teoria;
                var pagIni = request.PaginaInicial ?? 0;
                var pagFim = request.PaginaFinal ?? 0;

                if (pagIni < 0)
                {
                    throw new RegraNegocioException("A página/aula inicial não pode ser negativa.");
                }

                if (pagFim < 1)
                {
                    throw new RegraNegocioException("Informe uma página/aula final maior ou igual a 1.");
                }

                if (pagFim < pagIni)
                {
                    throw new RegraNegocioException(
                        "A página/aula final não pode ser menor que a página/aula inicial.");
                }

                if (pagFim > contexto.Material.TotalUnidades)
                {
                    throw new RegraNegocioException(
                        $"A página/aula final ({pagFim}) não pode ultrapassar o total cadastrado no material ({contexto.Material.TotalUnidades}). Atualize o total do material caso necessário.");
                }

                paginaInicial = pagIni;
                paginaFinal = pagFim;
            }
            else
            {
                tipoAtividade = TipoAtividadeEstudo.Questoes;
                ValidarQuestoes(request.QuestoesFeitas, request.QuestoesAcertadas, out var feitas, out var acertadas);
                questoesFeitas = feitas;
                questoesAcertadas = acertadas;
            }
        }
        else
        {
            if (!Enum.IsDefined(request.TipoAtividade))
            {
                throw new RegraNegocioException("Selecione um tipo de atividade válido.");
            }

            tipoAtividade = request.TipoAtividade;

            if (tipoAtividade == TipoAtividadeEstudo.Questoes)
            {
                ValidarQuestoes(request.QuestoesFeitas, request.QuestoesAcertadas, out var feitas, out var acertadas);
                questoesFeitas = feitas;
                questoesAcertadas = acertadas;
            }
        }

        var agora = DateTime.UtcNow;
        var sessao = new SessaoEstudo
        {
            ConcursoId = contexto.ConcursoAtivoId.Value,
            TopicoId = request.TopicoId,
            MaterialEstudoId = contexto.Material?.Id,
            TipoAtividade = tipoAtividade,
            DataSessao = request.DataSessao,
            DuracaoMinutos = request.DuracaoMinutos,
            PaginaInicial = paginaInicial,
            PaginaFinal = paginaFinal,
            QuestoesFeitas = questoesFeitas,
            QuestoesAcertadas = questoesAcertadas,
            CriadoEmUtc = agora,
            AtualizadoEmUtc = agora
        };

        var sessaoId = await repository.CriarSessaoAsync(sessao, cancellationToken);

        MaterialEstudoResponse? materialAtualizado = null;
        if (contexto.Material is not null)
        {
            var (matBruto, resumo) = await repository.ObterMaterialComResumoAsync(
                usuarioId,
                contexto.Material.Id,
                cancellationToken);

            if (matBruto is not null)
            {
                materialAtualizado = CalculadorMetricasEstudo.CalcularMaterial(matBruto, resumo);
            }
        }

        var blocoCicloAvancado = false;
        string? avisoCiclo = null;

        if (request.ConcluirBlocoCiclo && request.BlocoCicloIdParaConcluir.HasValue)
        {
            try
            {
                await rotacaoGuiadaService.AvancarBlocoAsync(
                    new AvancarBlocoCicloRequest { BlocoId = request.BlocoCicloIdParaConcluir.Value },
                    cancellationToken);
                blocoCicloAvancado = true;
            }
            catch (RecursoNaoEncontradoException)
            {
                avisoCiclo = "Sessão registrada com sucesso, mas o bloco do ciclo não estava mais disponível para avanço automático.";
            }
            catch (RegraNegocioException)
            {
                avisoCiclo = "Sessão registrada com sucesso, mas não foi possível avançar o bloco do ciclo automaticamente.";
            }
        }

        return new RegistrarSessaoResponse(
            sessaoId,
            contexto.ConcursoAtivoId.Value,
            request.TopicoId,
            materialAtualizado,
            blocoCicloAvancado,
            avisoCiclo);
    }

    private static void ValidarQuestoes(
        int? questoesFeitasInformadas,
        int? questoesAcertadasInformadas,
        out int feitas,
        out int acertadas)
    {
        feitas = questoesFeitasInformadas ?? 0;
        acertadas = questoesAcertadasInformadas ?? 0;

        if (feitas <= 0)
        {
            throw new RegraNegocioException("Informe a quantidade de questões feitas (maior que zero).");
        }

        if (acertadas < 0)
        {
            throw new RegraNegocioException("A quantidade de acertos não pode ser negativa.");
        }

        if (acertadas > feitas)
        {
            throw new RegraNegocioException(
                "A quantidade de acertos não pode ser maior que o total de questões feitas.");
        }
    }
}
