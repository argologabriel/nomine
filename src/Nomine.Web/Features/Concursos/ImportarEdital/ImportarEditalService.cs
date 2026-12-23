using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;
using Nomine.Web.Infrastructure.IA;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public sealed class ImportarEditalService(
    IExtratorEditalService extratorEditalService,
    IImportarEditalRepository repository,
    IUsuarioAtualService usuarioAtualService) : IImportarEditalService
{
    public async Task<EditalRascunhoResponse> ExtrairDePdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default)
    {
        await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (string.IsNullOrWhiteSpace(cargoAlvo))
        {
            throw new RegraNegocioException(
                "Informe o campo Cargo / Órgão antes de extrair o PDF para que a IA filtre apenas as matérias do seu cargo.");
        }

        if (tamanhoBytes > IExtratorEditalService.TamanhoMaximoPdfBytes)
        {
            throw new RegraNegocioException("O arquivo PDF excede o limite máximo de 10 MB.");
        }

        var extraido = await extratorEditalService.ExtrairDePdfAsync(
            arquivoPdf,
            nomeArquivo,
            tamanhoBytes,
            cargoAlvo,
            cancellationToken);

        return MapearRascunho(extraido);
    }

    public async Task<EditalRascunhoResponse> ExtrairDeTextoAsync(
        ExtrairEditalTextoRequest request,
        CancellationToken cancellationToken = default)
    {
        await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (string.IsNullOrWhiteSpace(request.TextoConteudoProgramatico))
        {
            throw new RegraNegocioException("Cole o texto do conteúdo programático antes de iniciar a extração.");
        }

        var extraido = await extratorEditalService.ExtrairDeTextoAsync(
            request.TextoConteudoProgramatico,
            request.CargoAlvo,
            cancellationToken);

        return MapearRascunho(extraido);
    }

    public async Task<ConcursoImportadoResponse> SalvarAsync(
        SalvarEditalImportadoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        var nomeConcurso = request.Nome?.Trim() ?? string.Empty;
        if (nomeConcurso.Length < 2 || nomeConcurso.Length > 150)
        {
            throw new RegraNegocioException("Informe o nome do concurso (entre 2 e 150 caracteres).");
        }

        var cargoOrgao = request.CargoOrgao?.Trim() ?? string.Empty;
        if (cargoOrgao.Length < 2 || cargoOrgao.Length > 150)
        {
            throw new RegraNegocioException("Informe o cargo ou órgão do concurso (entre 2 e 150 caracteres).");
        }

        var banca = string.IsNullOrWhiteSpace(request.Banca) ? null : request.Banca.Trim();
        if (banca is not null && banca.Length > 100)
        {
            throw new RegraNegocioException("A banca deve ter no máximo 100 caracteres.");
        }

        if (request.Materias.Count == 0)
        {
            throw new RegraNegocioException("Adicione pelo menos uma matéria antes de salvar o edital.");
        }

        var agora = DateTime.UtcNow;
        var concurso = new Concurso
        {
            UsuarioId = usuarioId,
            Nome = nomeConcurso,
            CargoOrgao = cargoOrgao,
            Banca = banca,
            DataProva = request.DataProva,
            Ativo = true,
            CriadoEmUtc = agora,
            AtualizadoEmUtc = agora
        };

        var ordemMateria = 1;
        foreach (var materiaReq in request.Materias)
        {
            var nomeMateria = materiaReq.Nome?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(nomeMateria) || nomeMateria.Length > 120)
            {
                throw new RegraNegocioException("Todas as matérias devem possuir nome válido (até 120 caracteres).");
            }

            var sigla = materiaReq.Sigla?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(sigla) || sigla.Length > 15)
            {
                throw new RegraNegocioException($"Informe uma sigla válida (até 15 caracteres) para a matéria \"{nomeMateria}\".");
            }

            if (materiaReq.Peso < 1 || materiaReq.Peso > 5)
            {
                throw new RegraNegocioException($"O peso da matéria \"{nomeMateria}\" deve estar entre 1 e 5.");
            }

            var materia = new Materia
            {
                Concurso = concurso,
                Nome = nomeMateria,
                Sigla = sigla,
                Peso = materiaReq.Peso,
                Ordem = ordemMateria++
            };

            var ordemTopico = 1;
            foreach (var topicoReq in materiaReq.Topicos)
            {
                var tituloTopico = topicoReq.Titulo?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(tituloTopico) || tituloTopico.Length > 200)
                {
                    throw new RegraNegocioException(
                        $"Todos os tópicos da matéria \"{nomeMateria}\" devem possuir título válido (até 200 caracteres).");
                }

                var topicoRaiz = new Topico
                {
                    Materia = materia,
                    Titulo = tituloTopico,
                    Ordem = ordemTopico++
                };

                materia.Topicos.Add(topicoRaiz);

                var ordemSubtopico = 1;
                foreach (var subReq in topicoReq.Subtopicos)
                {
                    var tituloSub = subReq.Titulo?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(tituloSub) || tituloSub.Length > 200)
                    {
                        throw new RegraNegocioException(
                            $"Todos os subtópicos do tópico \"{tituloTopico}\" devem possuir título válido (até 200 caracteres).");
                    }

                    var subtopico = new Topico
                    {
                        Materia = materia,
                        TopicoPai = topicoRaiz,
                        Titulo = tituloSub,
                        Ordem = ordemSubtopico++
                    };

                    topicoRaiz.Subtopicos.Add(subtopico);
                    materia.Topicos.Add(subtopico);
                }
            }

            concurso.Materias.Add(materia);
        }

        return await repository.SalvarComoAtivoAsync(concurso, cancellationToken);
    }

    private static EditalRascunhoResponse MapearRascunho(EditalExtraidoDto dto)
    {
        if (dto.Materias.Count == 0)
        {
            throw new RegraNegocioException(
                "Não foi possível extrair matérias do conteúdo enviado. Você pode continuar manualmente.");
        }

        return new EditalRascunhoResponse(
            dto.NomeConcursoSugerido,
            dto.CargoOrgaoSugerido,
            dto.BancaSugerida,
            dto.Materias
                .Select(m => new MateriaRascunhoResponse(
                    m.Nome,
                    m.Sigla,
                    Math.Clamp(m.Peso, 1, 5),
                    m.Topicos
                        .Select(t => new TopicoRascunhoResponse(t.Titulo, t.Subtopicos))
                        .ToList()))
                .ToList());
    }
}
