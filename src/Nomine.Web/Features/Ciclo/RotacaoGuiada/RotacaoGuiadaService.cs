using Nomine.Web.Exceptions;
using Nomine.Web.Features.Sessoes;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Ciclo.RotacaoGuiada;

public sealed class RotacaoGuiadaService(
    IRotacaoGuiadaRepository repository,
    IUsuarioAtualService usuarioAtualService) : IRotacaoGuiadaService
{
    public async Task<RotacaoGuiadaResponse> ObterRotacaoAtualAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        return await CarregarRotacaoAsync(usuarioId, cancellationToken);
    }

    public async Task<RotacaoGuiadaResponse> AvancarBlocoAsync(
        AvancarBlocoCicloRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.BlocoId <= 0)
        {
            throw new RegraNegocioException("Informe um bloco válido para avançar a rotação.");
        }

        var avancou = await repository.AvancarBlocoAsync(usuarioId, request.BlocoId, cancellationToken);
        if (!avancou)
        {
            throw new RecursoNaoEncontradoException("Bloco ativo do ciclo não encontrado.");
        }

        return await CarregarRotacaoAsync(usuarioId, cancellationToken);
    }

    private async Task<RotacaoGuiadaResponse> CarregarRotacaoAsync(
        string usuarioId,
        CancellationToken cancellationToken)
    {
        var brutos = await repository.ObterDadosRotacaoAtivaAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            return CriarIndisponivel(
                possuiConcursoAtivo: false,
                concursoId: null,
                nomeConcurso: null,
                cargoOrgao: null,
                MotivoIndisponibilidadeRotacao.SemConcursoAtivo,
                "Nenhum concurso ativo selecionado. Cadastre ou importe um edital para iniciar sua rotação de estudos.");
        }

        if (brutos.Materias.Count == 0)
        {
            return CriarIndisponivel(
                possuiConcursoAtivo: true,
                brutos.ConcursoId,
                brutos.NomeConcurso,
                brutos.CargoOrgao,
                MotivoIndisponibilidadeRotacao.SemMaterias,
                "O concurso ativo ainda não possui matérias cadastradas no edital.");
        }

        var horasSemanais = GeradorCicloEstudos.CalcularHorasSemanaisEfetivas(brutos.Preferencia);
        var materiasAtivasParaCiclo = brutos.Materias
            .Where(m => !m.PausadaNoCiclo)
            .Select(m => new MateriaParaCiclo(m.Id, m.Peso, m.Ordem))
            .ToList();

        if (!brutos.CicloId.HasValue)
        {
            if (materiasAtivasParaCiclo.Count == 0)
            {
                return CriarIndisponivel(
                    possuiConcursoAtivo: true,
                    brutos.ConcursoId,
                    brutos.NomeConcurso,
                    brutos.CargoOrgao,
                    MotivoIndisponibilidadeRotacao.TodasMateriasPausadas,
                    "Todas as matérias do concurso ativo estão pausadas no ciclo.");
            }

            if (horasSemanais <= 0m)
            {
                return CriarIndisponivel(
                    possuiConcursoAtivo: true,
                    brutos.ConcursoId,
                    brutos.NomeConcurso,
                    brutos.CargoOrgao,
                    MotivoIndisponibilidadeRotacao.SemDisponibilidadeSemanal,
                    "Configure sua disponibilidade semanal de horas em Preferências de Estudo para gerar seu ciclo.");
            }

            var blocosIniciais = GeradorCicloEstudos.GerarFila(materiasAtivasParaCiclo, horasSemanais);
            if (blocosIniciais.Count > 0)
            {
                await repository.CriarCicloInicialAsync(
                    usuarioId,
                    brutos.ConcursoId,
                    blocosIniciais,
                    cancellationToken);

                brutos = await repository.ObterDadosRotacaoAtivaAsync(usuarioId, cancellationToken) ?? brutos;
            }
        }
        else if (materiasAtivasParaCiclo.Count > 0)
        {
            var materiasNoCiclo = brutos.Blocos.Select(b => b.MateriaId).ToHashSet();
            var novasMaterias = brutos.Materias
                .Where(m => !m.PausadaNoCiclo && !materiasNoCiclo.Contains(m.Id))
                .ToList();

            if (novasMaterias.Count > 0)
            {
                var novosBlocos = novasMaterias
                    .Select(m => (
                        m.Id,
                        GeradorCicloEstudos.CalcularDuracaoInicialNovaMateria(
                            m.Peso,
                            materiasAtivasParaCiclo,
                            horasSemanais)))
                    .ToList();

                await repository.AnexarBlocosNovasMateriasAsync(
                    usuarioId,
                    brutos.ConcursoId,
                    novosBlocos,
                    cancellationToken);

                brutos = await repository.ObterDadosRotacaoAtivaAsync(usuarioId, cancellationToken) ?? brutos;
            }
        }

        var mapaMaterias = brutos.Materias.ToDictionary(m => m.Id);

        var blocosAtivos = brutos.Blocos
            .Where(b => mapaMaterias.TryGetValue(b.MateriaId, out var materia) && !materia.PausadaNoCiclo)
            .ToList();

        if (blocosAtivos.Count == 0)
        {
            if (brutos.CicloId.HasValue && brutos.BlocoAtualId.HasValue)
            {
                await repository.AtualizarBlocoAtualAsync(
                    usuarioId,
                    brutos.ConcursoId,
                    null,
                    cancellationToken);
            }

            return CriarIndisponivel(
                possuiConcursoAtivo: true,
                brutos.ConcursoId,
                brutos.NomeConcurso,
                brutos.CargoOrgao,
                MotivoIndisponibilidadeRotacao.TodasMateriasPausadas,
                "Todas as matérias do ciclo estão pausadas. Reative ao menos uma matéria no Ciclo de Estudos para retomar a rotação.");
        }

        var indiceAtual = brutos.BlocoAtualId.HasValue
            ? blocosAtivos.FindIndex(b => b.Id == brutos.BlocoAtualId.Value)
            : -1;

        if (indiceAtual < 0)
        {
            indiceAtual = 0;
            if (brutos.CicloId.HasValue)
            {
                await repository.AtualizarBlocoAtualAsync(
                    usuarioId,
                    brutos.ConcursoId,
                    blocosAtivos[0].Id,
                    cancellationToken);
            }
        }

        var blocoAtualBruto = blocosAtivos[indiceAtual];
        var materiaAtual = mapaMaterias[blocoAtualBruto.MateriaId];

        var blocoAtual = new BlocoAtualEstudoResponse(
            blocoAtualBruto.Id,
            materiaAtual.Id,
            materiaAtual.Nome,
            materiaAtual.Sigla,
            materiaAtual.Peso,
            blocoAtualBruto.DuracaoMinutos,
            blocoAtualBruto.Ordem);

        var topicosBrutos = await repository.ObterTopicosMateriaAsync(
            usuarioId,
            materiaAtual.Id,
            cancellationToken);

        var (materiaisBrutos, resumosMateriais) = await repository.ObterMateriaisEResumosMateriaAsync(
            usuarioId,
            materiaAtual.Id,
            cancellationToken);

        var mapaResumos = resumosMateriais.ToDictionary(r => r.MaterialEstudoId);
        var materiaisPorTopico = materiaisBrutos
            .GroupBy(m => m.TopicoId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<MaterialEstudoResponse>)g
                    .Select(m => CalculadorMetricasEstudo.CalcularMaterial(
                        m,
                        mapaResumos.TryGetValue(m.Id, out var resumo) ? resumo : null))
                    .ToList());

        var topicosFolha = ExtrairNosFolhaOrdenados(topicosBrutos, materiaisPorTopico);
        var topicoSugerido = topicosFolha.FirstOrDefault(t => t.MaterialSugeridoId.HasValue)
            ?? (topicosFolha.Count > 0 ? topicosFolha[0] : null);

        var proximosBlocos = new List<ProximoBlocoFilaResponse>(Math.Max(0, blocosAtivos.Count - 1));
        for (var passo = 1; passo < blocosAtivos.Count; passo++)
        {
            var proximo = blocosAtivos[(indiceAtual + passo) % blocosAtivos.Count];
            var mat = mapaMaterias[proximo.MateriaId];
            proximosBlocos.Add(new ProximoBlocoFilaResponse(
                proximo.Id,
                mat.Id,
                mat.Nome,
                mat.Sigla,
                proximo.DuracaoMinutos,
                proximo.Ordem,
                passo));
        }

        return new RotacaoGuiadaResponse(
            PossuiConcursoAtivo: true,
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            PossuiCicloDisponivel: true,
            MotivoIndisponibilidadeRotacao.Nenhum,
            MensagemIndisponibilidade: null,
            NumeroVolta: Math.Max(1, brutos.NumeroVolta),
            PosicaoBlocoAtual: indiceAtual + 1,
            TotalBlocosAtivos: blocosAtivos.Count,
            BlocoAtual: blocoAtual,
            TopicoSugerido: topicoSugerido,
            TopicosFolhaMateria: topicosFolha,
            ProximosBlocos: proximosBlocos);
    }

    private static List<TopicoSugeridoResponse> ExtrairNosFolhaOrdenados(
        IReadOnlyList<TopicoRotacaoBruto> topicos,
        IReadOnlyDictionary<int, IReadOnlyList<MaterialEstudoResponse>> materiaisPorTopico)
    {
        if (topicos.Count == 0)
        {
            return [];
        }

        var raizes = topicos
            .Where(t => !t.TopicoPaiId.HasValue)
            .OrderBy(t => t.Ordem)
            .ThenBy(t => t.Id)
            .ToList();

        var filhosPorPai = topicos
            .Where(t => t.TopicoPaiId.HasValue)
            .GroupBy(t => t.TopicoPaiId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(t => t.Ordem).ThenBy(t => t.Id).ToList());

        var resultado = new List<TopicoSugeridoResponse>();

        foreach (var raiz in raizes)
        {
            if (filhosPorPai.TryGetValue(raiz.Id, out var subtopicos) && subtopicos.Count > 0)
            {
                foreach (var sub in subtopicos)
                {
                    var mats = materiaisPorTopico.TryGetValue(sub.Id, out var lista) ? lista : [];
                    var sugeridoId = mats.FirstOrDefault(m => !m.Concluido)?.Id;

                    resultado.Add(new TopicoSugeridoResponse(
                        sub.Id,
                        raiz.Id,
                        raiz.Titulo,
                        sub.Titulo,
                        $"{raiz.Titulo} › {sub.Titulo}",
                        mats,
                        sugeridoId));
                }
            }
            else
            {
                var mats = materiaisPorTopico.TryGetValue(raiz.Id, out var lista) ? lista : [];
                var sugeridoId = mats.FirstOrDefault(m => !m.Concluido)?.Id;

                resultado.Add(new TopicoSugeridoResponse(
                    raiz.Id,
                    null,
                    null,
                    raiz.Titulo,
                    raiz.Titulo,
                    mats,
                    sugeridoId));
            }
        }

        return resultado;
    }

    private static RotacaoGuiadaResponse CriarIndisponivel(
        bool possuiConcursoAtivo,
        int? concursoId,
        string? nomeConcurso,
        string? cargoOrgao,
        MotivoIndisponibilidadeRotacao motivo,
        string mensagem) =>
        new(
            possuiConcursoAtivo,
            concursoId,
            nomeConcurso,
            cargoOrgao,
            PossuiCicloDisponivel: false,
            motivo,
            mensagem,
            NumeroVolta: 1,
            PosicaoBlocoAtual: 0,
            TotalBlocosAtivos: 0,
            BlocoAtual: null,
            TopicoSugerido: null,
            TopicosFolhaMateria: [],
            ProximosBlocos: []);
}
