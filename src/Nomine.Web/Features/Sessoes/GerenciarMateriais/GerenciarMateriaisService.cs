using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Sessoes.GerenciarMateriais;

public sealed class GerenciarMateriaisService(
    IGerenciarMateriaisRepository repository,
    IUsuarioAtualService usuarioAtualService) : IGerenciarMateriaisService
{
    public async Task<IReadOnlyList<MaterialEstudoResponse>> ListarPorTopicoAsync(
        int topicoId,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var (encontrado, _) = await repository.ObterInfoTopicoAsync(usuarioId, topicoId, cancellationToken);
        if (!encontrado)
        {
            throw new RecursoNaoEncontradoException("Tópico não encontrado.");
        }

        var materiaisBrutos = await repository.ListarMateriaisPorTopicoAsync(
            usuarioId,
            topicoId,
            cancellationToken);

        if (materiaisBrutos.Count == 0)
        {
            return [];
        }

        var ids = materiaisBrutos.Select(m => m.Id).ToList();
        var resumos = await repository.ObterResumoSessoesPorMateriaisAsync(
            usuarioId,
            ids,
            cancellationToken);

        var mapaResumos = resumos.ToDictionary(r => r.MaterialEstudoId);

        return materiaisBrutos
            .Select(m => CalculadorMetricasEstudo.CalcularMaterial(
                m,
                mapaResumos.TryGetValue(m.Id, out var resumo) ? resumo : null))
            .ToList();
    }

    public async Task SalvarMaterialAsync(
        SalvarMaterialRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length < 2 || nome.Length > 150)
        {
            throw new RegraNegocioException("Informe o nome do material (entre 2 e 150 caracteres).");
        }

        if (!Enum.IsDefined(request.Tipo))
        {
            throw new RegraNegocioException("Selecione um tipo de material válido.");
        }

        if (request.TotalUnidades <= 0)
        {
            var rotulo = request.Tipo == TipoMaterialEstudo.Teoria
                ? "total de páginas/aulas"
                : "meta de questões";
            throw new RegraNegocioException($"Informe um valor maior que zero para o {rotulo}.");
        }

        string? urlNormalizada = null;
        if (request.Tipo == TipoMaterialEstudo.CadernoQuestoes && !string.IsNullOrWhiteSpace(request.UrlExterna))
        {
            var url = request.UrlExterna.Trim();
            if (url.Length > 500)
            {
                throw new RegraNegocioException("O endereço externo deve ter no máximo 500 caracteres.");
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new RegraNegocioException(
                    "Informe um endereço externo válido começando com http:// ou https://.");
            }

            urlNormalizada = url;
        }

        if (request.Id.HasValue)
        {
            var infoEdicao = await repository.ObterInfoMaterialParaEdicaoAsync(
                usuarioId,
                request.Id.Value,
                cancellationToken);

            if (infoEdicao is null)
            {
                throw new RecursoNaoEncontradoException("Material não encontrado.");
            }

            if (request.Tipo != infoEdicao.Tipo)
            {
                throw new RegraNegocioException(
                    "Não é possível alterar o tipo de um material já cadastrado.");
            }

            if (infoEdicao.Tipo == TipoMaterialEstudo.Teoria
                && request.TotalUnidades < infoEdicao.MaiorPaginaRegistrada)
            {
                throw new RegraNegocioException(
                    $"O total de páginas/aulas não pode ser menor que a maior página/aula já alcançada ({infoEdicao.MaiorPaginaRegistrada}).");
            }

            var atualizado = await repository.EditarMaterialAsync(
                usuarioId,
                request.Id.Value,
                nome,
                request.TotalUnidades,
                infoEdicao.Tipo == TipoMaterialEstudo.CadernoQuestoes ? urlNormalizada : null,
                cancellationToken);

            if (!atualizado)
            {
                throw new RecursoNaoEncontradoException("Material não encontrado.");
            }

            return;
        }

        var (topicoEncontrado, possuiSubtopicos) = await repository.ObterInfoTopicoAsync(
            usuarioId,
            request.TopicoId,
            cancellationToken);

        if (!topicoEncontrado)
        {
            throw new RecursoNaoEncontradoException("Tópico não encontrado.");
        }

        if (possuiSubtopicos)
        {
            throw new RegraNegocioException(
                "Materiais só podem ser vinculados a nós folha (subtópicos ou tópicos sem subtópicos).");
        }

        await repository.CriarMaterialAsync(
            request.TopicoId,
            request.Tipo,
            nome,
            request.TotalUnidades,
            urlNormalizada,
            cancellationToken);
    }

    public async Task ExcluirMaterialAsync(
        int materialId,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var excluido = await repository.ExcluirMaterialAsync(usuarioId, materialId, cancellationToken);

        if (!excluido)
        {
            throw new RecursoNaoEncontradoException("Material não encontrado.");
        }
    }
}
