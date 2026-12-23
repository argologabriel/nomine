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

        var validados = ValidadorSessaoEstudo.ValidarENormalizar(
            request.DataSessao,
            request.DuracaoMinutos,
            request.TipoAtividade,
            request.PaginaInicial,
            request.PaginaFinal,
            request.QuestoesFeitas,
            request.QuestoesAcertadas,
            contexto.Material);

        var agora = DateTime.UtcNow;
        var sessao = new SessaoEstudo
        {
            ConcursoId = contexto.ConcursoAtivoId.Value,
            TopicoId = request.TopicoId,
            MaterialEstudoId = contexto.Material?.Id,
            TipoAtividade = validados.TipoAtividade,
            DataSessao = validados.DataSessao,
            DuracaoMinutos = validados.DuracaoMinutos,
            PaginaInicial = validados.PaginaInicial,
            PaginaFinal = validados.PaginaFinal,
            QuestoesFeitas = validados.QuestoesFeitas,
            QuestoesAcertadas = validados.QuestoesAcertadas,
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
}
