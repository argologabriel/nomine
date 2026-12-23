using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Concursos.ListarConcursos;

public sealed class ListarConcursosService(
    IListarConcursosRepository repository,
    IUsuarioAtualService usuarioAtualService) : IListarConcursosService
{
    public async Task<IReadOnlyList<ConcursoResumoResponse>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        return await repository.ListarPorUsuarioAsync(usuarioId, cancellationToken);
    }

    public async Task<ConcursoAtivoResponse?> ObterAtivoAsync(CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        return await repository.ObterAtivoPorUsuarioAsync(usuarioId, cancellationToken);
    }

    public async Task<ConcursoResumoResponse> CriarAsync(
        CriarConcursoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var nome = NormalizarObrigatorio(request.Nome, "Informe o nome do concurso.", 150);
        var cargoOrgao = NormalizarObrigatorio(request.CargoOrgao, "Informe o cargo ou órgão.", 150);
        var banca = NormalizarOpcional(request.Banca, 100);

        var agora = DateTime.UtcNow;
        var concurso = new Concurso
        {
            UsuarioId = usuarioId,
            Nome = nome,
            CargoOrgao = cargoOrgao,
            Banca = banca,
            DataProva = request.DataProva,
            CriadoEmUtc = agora,
            AtualizadoEmUtc = agora
        };

        return await repository.CriarAsync(concurso, cancellationToken);
    }

    public async Task EditarAsync(EditarConcursoRequest request, CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var nome = NormalizarObrigatorio(request.Nome, "Informe o nome do concurso.", 150);
        var cargoOrgao = NormalizarObrigatorio(request.CargoOrgao, "Informe o cargo ou órgão.", 150);
        var banca = NormalizarOpcional(request.Banca, 100);

        var atualizado = await repository.EditarAsync(
            request.Id,
            usuarioId,
            nome,
            cargoOrgao,
            banca,
            request.DataProva,
            cancellationToken);

        if (!atualizado)
        {
            throw new RecursoNaoEncontradoException("Concurso não encontrado.");
        }
    }

    public async Task DefinirAtivoAsync(int concursoId, CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var atualizado = await repository.DefinirAtivoAsync(concursoId, usuarioId, cancellationToken);
        if (!atualizado)
        {
            throw new RecursoNaoEncontradoException("Concurso não encontrado.");
        }
    }

    public async Task<bool> ExcluirAsync(int concursoId, CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var (encontrado, eraAtivo) = await repository.ExcluirAsync(concursoId, usuarioId, cancellationToken);
        if (!encontrado)
        {
            throw new RecursoNaoEncontradoException("Concurso não encontrado.");
        }

        return eraAtivo;
    }

    private static string NormalizarObrigatorio(string valor, string mensagemVazio, int maxLength)
    {
        var limpo = valor?.Trim() ?? string.Empty;
        if (limpo.Length < 2)
        {
            throw new RegraNegocioException(mensagemVazio);
        }

        if (limpo.Length > maxLength)
        {
            throw new RegraNegocioException($"O texto informado excede o limite de {maxLength} caracteres.");
        }

        return limpo;
    }

    private static string? NormalizarOpcional(string? valor, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var limpo = valor.Trim();
        if (limpo.Length > maxLength)
        {
            throw new RegraNegocioException($"A banca deve ter no máximo {maxLength} caracteres.");
        }

        return limpo;
    }
}
