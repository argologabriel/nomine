using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Ciclo.GerenciarCiclo;

public sealed class GerenciarCicloService(
    IGerenciarCicloRepository repository,
    IUsuarioAtualService usuarioAtualService) : IGerenciarCicloService
{
    public async Task<CicloEstudoResponse> ObterCicloAtivoAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    public async Task<CicloEstudoResponse> ReordenarBlocosAsync(
        ReordenarBlocosCicloRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.BlocosIdsOrdenados is null || request.BlocosIdsOrdenados.Count == 0)
        {
            throw new RegraNegocioException("Informe a nova ordenação dos blocos do ciclo.");
        }

        if (request.BlocosIdsOrdenados.Distinct().Count() != request.BlocosIdsOrdenados.Count)
        {
            throw new RegraNegocioException("A ordenação informada contém blocos duplicados.");
        }

        var reordenado = await repository.ReordenarBlocosAsync(
            usuarioId,
            request.BlocosIdsOrdenados,
            cancellationToken);

        if (!reordenado)
        {
            throw new RegraNegocioException(
                "A ordenação informada não corresponde aos blocos atuais do ciclo.");
        }

        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    public async Task<CicloEstudoResponse> AtualizarDuracaoBlocoAsync(
        AtualizarDuracaoBlocoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (!GeradorCicloEstudos.EhDuracaoValida(request.DuracaoMinutos))
        {
            throw new RegraNegocioException(
                "A duração do bloco deve ser múltipla de 15 minutos, entre 30 e 90 minutos.");
        }

        var atualizado = await repository.AtualizarDuracaoBlocoAsync(
            usuarioId,
            request.BlocoId,
            request.DuracaoMinutos,
            cancellationToken);

        if (!atualizado)
        {
            throw new RecursoNaoEncontradoException("Bloco do ciclo não encontrado.");
        }

        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    public async Task<CicloEstudoResponse> AtualizarPesoMateriaAsync(
        AtualizarPesoMateriaCicloRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.Peso < 1 || request.Peso > 5)
        {
            throw new RegraNegocioException("O peso da matéria deve estar entre 1 e 5.");
        }

        var atualizado = await repository.AtualizarPesoMateriaAsync(
            usuarioId,
            request.MateriaId,
            request.Peso,
            cancellationToken);

        if (!atualizado)
        {
            throw new RecursoNaoEncontradoException("Matéria não encontrada no concurso ativo.");
        }

        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    public async Task<CicloEstudoResponse> AlternarPausaMateriaAsync(
        AlternarPausaMateriaCicloRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var brutos = await repository.ObterDadosCicloAtivoAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            throw new RegraNegocioException("Defina um concurso ativo antes de gerenciar o ciclo.");
        }

        var materiaAlvo = brutos.Materias.FirstOrDefault(m => m.Id == request.MateriaId);
        if (materiaAlvo is null)
        {
            throw new RecursoNaoEncontradoException("Matéria não encontrada no concurso ativo.");
        }

        var horasSemanais = GeradorCicloEstudos.CalcularHorasSemanaisEfetivas(brutos.Preferencia);
        var materiasParaCalculo = brutos.Materias
            .Where(m => !m.PausadaNoCiclo || m.Id == request.MateriaId)
            .Select(m => new MateriaParaCiclo(m.Id, m.Peso, m.Ordem))
            .ToList();

        var duracaoInicial = GeradorCicloEstudos.CalcularDuracaoInicialNovaMateria(
            materiaAlvo.Peso,
            materiasParaCalculo,
            horasSemanais);

        var atualizado = await repository.AlternarPausaMateriaAsync(
            usuarioId,
            request.MateriaId,
            request.Pausada,
            duracaoInicial,
            cancellationToken);

        if (!atualizado)
        {
            throw new RecursoNaoEncontradoException("Matéria não encontrada no concurso ativo.");
        }

        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    public async Task<CicloEstudoResponse> RegerarCicloAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var brutos = await repository.ObterDadosCicloAtivoAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            throw new RegraNegocioException("Defina um concurso ativo antes de regerar o ciclo.");
        }

        var horasSemanais = GeradorCicloEstudos.CalcularHorasSemanaisEfetivas(brutos.Preferencia);
        if (horasSemanais <= 0m)
        {
            throw new RegraNegocioException(
                "Configure sua disponibilidade semanal em Preferências de Estudo antes de regerar o ciclo.");
        }

        var materiasAtivas = brutos.Materias
            .Where(m => !m.PausadaNoCiclo)
            .Select(m => new MateriaParaCiclo(m.Id, m.Peso, m.Ordem))
            .ToList();

        if (materiasAtivas.Count == 0)
        {
            throw new RegraNegocioException(
                "Ative ao menos uma matéria no ciclo antes de regerar.");
        }

        var novosBlocos = GeradorCicloEstudos.GerarFila(materiasAtivas, horasSemanais);
        if (novosBlocos.Count == 0)
        {
            throw new RegraNegocioException("Não foi possível gerar blocos para o ciclo atual.");
        }

        var regerado = await repository.RegerarCicloAsync(
            usuarioId,
            brutos.ConcursoId,
            novosBlocos,
            cancellationToken);

        if (!regerado)
        {
            throw new RecursoNaoEncontradoException("Concurso ativo não encontrado.");
        }

        return await CarregarESincronizarCicloAsync(usuarioId, cancellationToken);
    }

    private async Task<CicloEstudoResponse> CarregarESincronizarCicloAsync(
        string usuarioId,
        CancellationToken cancellationToken)
    {
        var brutos = await repository.ObterDadosCicloAtivoAsync(usuarioId, cancellationToken);

        if (brutos is null)
        {
            return new CicloEstudoResponse(
                ConcursoId: null,
                NomeConcurso: null,
                CargoOrgao: null,
                HorasSemanaisConfiguradas: 0m,
                PossuiConcursoAtivo: false,
                PossuiMaterias: false,
                PossuiDisponibilidadeConfigurada: false,
                PossuiCicloGerado: false,
                BlocoAtualId: null,
                NumeroVolta: 1,
                TotalMinutosAtivos: 0,
                TotalBlocosAtivos: 0,
                Blocos: [],
                Materias: []);
        }

        var horasSemanais = GeradorCicloEstudos.CalcularHorasSemanaisEfetivas(brutos.Preferencia);
        var possuiMaterias = brutos.Materias.Count > 0;
        var possuiDisponibilidade = horasSemanais > 0m;

        var materiasAtivasParaCiclo = brutos.Materias
            .Where(m => !m.PausadaNoCiclo)
            .Select(m => new MateriaParaCiclo(m.Id, m.Peso, m.Ordem))
            .ToList();

        if (!brutos.CicloId.HasValue)
        {
            if (possuiMaterias && possuiDisponibilidade && materiasAtivasParaCiclo.Count > 0)
            {
                var blocosIniciais = GeradorCicloEstudos.GerarFila(materiasAtivasParaCiclo, horasSemanais);
                if (blocosIniciais.Count > 0)
                {
                    await repository.CriarCicloInicialAsync(
                        usuarioId,
                        brutos.ConcursoId,
                        blocosIniciais,
                        cancellationToken);

                    brutos = await repository.ObterDadosCicloAtivoAsync(usuarioId, cancellationToken) ?? brutos;
                }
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

                brutos = await repository.ObterDadosCicloAtivoAsync(usuarioId, cancellationToken) ?? brutos;
            }
        }

        var mapaMaterias = brutos.Materias.ToDictionary(m => m.Id);
        var blocoAtualResolvido = ResolverBlocoAtualValido(brutos.Blocos, mapaMaterias, brutos.BlocoAtualId);

        if (brutos.CicloId.HasValue && blocoAtualResolvido != brutos.BlocoAtualId)
        {
            await repository.AtualizarBlocoAtualAsync(
                usuarioId,
                brutos.ConcursoId,
                blocoAtualResolvido,
                cancellationToken);
        }

        var blocosResp = new List<BlocoCicloItemResponse>(brutos.Blocos.Count);
        foreach (var bloco in brutos.Blocos)
        {
            if (!mapaMaterias.TryGetValue(bloco.MateriaId, out var materia))
            {
                continue;
            }

            blocosResp.Add(new BlocoCicloItemResponse(
                bloco.Id,
                bloco.MateriaId,
                materia.Nome,
                materia.Sigla,
                materia.Peso,
                materia.PausadaNoCiclo,
                bloco.DuracaoMinutos,
                bloco.Ordem,
                EhBlocoAtual: blocoAtualResolvido.HasValue && bloco.Id == blocoAtualResolvido.Value));
        }

        var blocosPorMateria = blocosResp
            .GroupBy(b => b.MateriaId)
            .ToDictionary(g => g.Key, g => (Qtd: g.Count(), Minutos: g.Sum(x => x.DuracaoMinutos)));

        var materiasResp = brutos.Materias
            .Select(m =>
            {
                var resumo = blocosPorMateria.TryGetValue(m.Id, out var info)
                    ? info
                    : (Qtd: 0, Minutos: 0);
                return new MateriaCicloResumoResponse(
                    m.Id,
                    m.Nome,
                    m.Sigla,
                    m.Peso,
                    m.PausadaNoCiclo,
                    resumo.Qtd,
                    resumo.Minutos);
            })
            .ToList();

        var totalMinutosAtivos = blocosResp
            .Where(b => !b.MateriaPausada)
            .Sum(b => b.DuracaoMinutos);

        var totalBlocosAtivos = blocosResp.Count(b => !b.MateriaPausada);

        return new CicloEstudoResponse(
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            horasSemanais,
            PossuiConcursoAtivo: true,
            PossuiMaterias: possuiMaterias,
            PossuiDisponibilidadeConfigurada: possuiDisponibilidade,
            PossuiCicloGerado: brutos.CicloId.HasValue && blocosResp.Count > 0,
            BlocoAtualId: blocoAtualResolvido,
            NumeroVolta: brutos.NumeroVolta,
            TotalMinutosAtivos: totalMinutosAtivos,
            TotalBlocosAtivos: totalBlocosAtivos,
            Blocos: blocosResp,
            Materias: materiasResp);
    }

    private static int? ResolverBlocoAtualValido(
        IReadOnlyList<BlocoCicloBruto> blocos,
        Dictionary<int, MateriaCicloBruta> mapaMaterias,
        int? blocoAtualId)
    {
        if (blocos.Count == 0)
        {
            return null;
        }

        if (blocoAtualId.HasValue)
        {
            var atual = blocos.FirstOrDefault(b => b.Id == blocoAtualId.Value);
            if (atual is not null
                && mapaMaterias.TryGetValue(atual.MateriaId, out var materiaAtual)
                && !materiaAtual.PausadaNoCiclo)
            {
                return atual.Id;
            }
        }

        foreach (var bloco in blocos)
        {
            if (mapaMaterias.TryGetValue(bloco.MateriaId, out var materia) && !materia.PausadaNoCiclo)
            {
                return bloco.Id;
            }
        }

        return null;
    }
}
