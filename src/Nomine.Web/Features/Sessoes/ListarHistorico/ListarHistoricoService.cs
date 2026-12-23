using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public sealed class ListarHistoricoService(
    IListarHistoricoRepository repository,
    IUsuarioAtualService usuarioAtualService) : IListarHistoricoService
{
    public async Task<ListarHistoricoResponse> ObterHistoricoAsync(
        ListarHistoricoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.DataInicial.HasValue
            && request.DataFinal.HasValue
            && request.DataInicial.Value > request.DataFinal.Value)
        {
            throw new RegraNegocioException("A data inicial não pode ser posterior à data final.");
        }

        if (request.TipoAtividade.HasValue && !Enum.IsDefined(request.TipoAtividade.Value))
        {
            throw new RegraNegocioException("Selecione um tipo de atividade válido.");
        }

        var ordenacao = Enum.IsDefined(request.Ordenacao)
            ? request.Ordenacao
            : OrdenacaoHistorico.DataMaisRecente;

        var pagina = Math.Max(1, request.Pagina);
        var tamanhoPagina = Math.Clamp(request.TamanhoPagina, 5, 50);
        var termo = string.IsNullOrWhiteSpace(request.TermoBusca) ? null : request.TermoBusca.Trim();
        var materiaId = request.MateriaId is > 0 ? request.MateriaId : null;

        var filtro = new FiltroHistoricoConsulta(
            materiaId,
            request.TipoAtividade,
            request.DataInicial,
            request.DataFinal,
            termo,
            ordenacao,
            pagina,
            tamanhoPagina);

        var brutos = await repository.ObterHistoricoAsync(usuarioId, filtro, cancellationToken);

        if (brutos is null)
        {
            return new ListarHistoricoResponse(
                PossuiConcursoAtivo: false,
                ConcursoId: null,
                NomeConcurso: null,
                CargoOrgao: null,
                TotalSessoesNoConcurso: 0,
                ResumoFiltro: ResumoHistoricoResponse.Zerado,
                PaginaAtual: 1,
                TamanhoPagina: tamanhoPagina,
                TotalPaginas: 1,
                Itens: [],
                MateriasFiltro: []);
        }

        var taxaResumo = CalculadorMetricasEstudo.CalcularTaxaAcerto(
            brutos.QuestoesFeitasFiltradas,
            brutos.QuestoesAcertadasFiltradas);

        var resumo = new ResumoHistoricoResponse(
            brutos.TotalRegistrosFiltrados,
            brutos.TempoTotalMinutosFiltrados,
            brutos.QuestoesFeitasFiltradas,
            brutos.QuestoesAcertadasFiltradas,
            taxaResumo);

        var itens = brutos.Itens
            .Select(item => new ItemHistoricoSessaoResponse(
                item.Id,
                item.DataSessao,
                item.MateriaId,
                item.SiglaMateria,
                item.NomeMateria,
                item.TopicoId,
                item.TopicoPaiTitulo,
                item.TopicoTitulo,
                string.IsNullOrWhiteSpace(item.TopicoPaiTitulo)
                    ? item.TopicoTitulo
                    : $"{item.TopicoPaiTitulo} › {item.TopicoTitulo}",
                item.MaterialEstudoId,
                item.NomeMaterial,
                item.TipoMaterial,
                item.TipoAtividade,
                item.DuracaoMinutos,
                item.PaginaInicial,
                item.PaginaFinal,
                item.QuestoesFeitas,
                item.QuestoesAcertadas,
                CalculadorMetricasEstudo.CalcularTaxaAcerto(
                    item.QuestoesFeitas ?? 0,
                    item.QuestoesAcertadas ?? 0)))
            .ToList();

        return new ListarHistoricoResponse(
            PossuiConcursoAtivo: true,
            brutos.ConcursoId,
            brutos.NomeConcurso,
            brutos.CargoOrgao,
            brutos.TotalSessoesNoConcurso,
            resumo,
            brutos.PaginaAtual,
            brutos.TamanhoPagina,
            brutos.TotalPaginas,
            itens,
            brutos.MateriasFiltro);
    }

    public async Task EditarSessaoAsync(
        EditarSessaoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.SessaoId <= 0)
        {
            throw new RegraNegocioException("Sessão inválida.");
        }

        if (request.TopicoId <= 0)
        {
            throw new RegraNegocioException("Selecione um tópico folha válido.");
        }

        var contexto = await repository.ObterContextoEdicaoAsync(
            usuarioId,
            request.SessaoId,
            request.TopicoId,
            request.MaterialEstudoId,
            cancellationToken);

        if (!contexto.ConcursoAtivoId.HasValue)
        {
            throw new RegraNegocioException("Defina um concurso ativo antes de editar uma sessão.");
        }

        if (!contexto.SessaoEncontrada)
        {
            throw new RecursoNaoEncontradoException("Sessão de estudo não encontrada no concurso ativo.");
        }

        if (!contexto.TopicoEncontrado)
        {
            throw new RecursoNaoEncontradoException("Tópico não encontrado no concurso ativo.");
        }

        if (contexto.TopicoPossuiSubtopicos)
        {
            throw new RegraNegocioException(
                "Sessões de estudo devem ser vinculadas a nós folha (subtópicos ou tópicos sem subtópicos).");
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

        var atualizada = await repository.AtualizarSessaoAsync(
            usuarioId,
            request.SessaoId,
            request.TopicoId,
            contexto.Material?.Id,
            validados,
            cancellationToken);

        if (!atualizada)
        {
            throw new RecursoNaoEncontradoException("Sessão de estudo não encontrada no concurso ativo.");
        }
    }

    public async Task ExcluirSessaoAsync(
        int sessaoId,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (sessaoId <= 0)
        {
            throw new RegraNegocioException("Sessão inválida.");
        }

        var excluida = await repository.ExcluirSessaoAsync(usuarioId, sessaoId, cancellationToken);
        if (!excluida)
        {
            throw new RecursoNaoEncontradoException("Sessão de estudo não encontrada no concurso ativo.");
        }
    }
}
