using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Infrastructure.IA;

public sealed class ExtratorEditalGeminiService(
    IHttpClientFactory httpClientFactory,
    IOptions<IAOptions> iaOptions,
    ILogger<ExtratorEditalGeminiService> logger) : IExtratorEditalService
{
    private const string PromptSistema = """
        Você é um especialista em editais de concursos públicos brasileiros.
        Sua tarefa é extrair exclusivamente o conteúdo programático estruturado do edital enviado (PDF ou texto).

        Regras obrigatórias:
        1. Retorne apenas JSON válido aderente ao schema configurado.
        2. Extraia, quando claramente identificáveis no documento: nome sugerido do concurso, cargo/órgão e banca organizadora; caso contrário, retorne null nesses campos.
        3. Extraia apenas as matérias/disciplinas e seus respectivos conteúdos programáticos. Ignore cronogramas, inscrições, isenção de taxa, documentação de posse, regras de recurso, anexos administrativos e notas de rodapé.
        4. Respeite estritamente a hierarquia máxima de 3 níveis: Matéria -> Tópico -> Subtópico (subtópicos são strings simples). Se o edital tiver um quarto nível, incorpore-o de forma concisa no subtópico ou tópico correspondente sem perder o conteúdo.
        5. Para cada matéria, sugira uma sigla curta em letras maiúsculas (ex.: LP, DC, DA, RLM, INF, TI) com até 15 caracteres.
        6. Atribua a cada matéria um peso inteiro entre 1 e 5 de acordo com o peso, pontuação ou relevância indicados no edital; quando não houver indicação clara, use 3.
        7. Mantenha títulos fiéis ao edital, claros e concisos (matéria até 120 caracteres; tópico e subtópico até 200 caracteres), removendo numerações redundantes quando apropriado.
        8. Quando o usuário informar um cargo alvo específico, extraia EXCLUSIVAMENTE as matérias aplicáveis a esse cargo (conhecimentos básicos/comuns exigidos para esse cargo e os conhecimentos específicos desse cargo). Descarte completamente matérias e conhecimentos específicos pertencentes apenas a outros cargos do edital.
        """;

    private static readonly JsonSerializerOptions JsonOptionsLeitura = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions JsonOptionsEscrita = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly object ResponseSchema = new
    {
        type = "OBJECT",
        properties = new
        {
            nomeConcursoSugerido = new { type = "STRING", nullable = true },
            cargoOrgaoSugerido = new { type = "STRING", nullable = true },
            bancaSugerida = new { type = "STRING", nullable = true },
            materias = new
            {
                type = "ARRAY",
                items = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        nome = new { type = "STRING" },
                        sigla = new { type = "STRING" },
                        peso = new { type = "INTEGER" },
                        topicos = new
                        {
                            type = "ARRAY",
                            items = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    titulo = new { type = "STRING" },
                                    subtopicos = new
                                    {
                                        type = "ARRAY",
                                        items = new { type = "STRING" }
                                    }
                                },
                                required = new[] { "titulo", "subtopicos" }
                            }
                        }
                    },
                    required = new[] { "nome", "sigla", "peso", "topicos" }
                }
            }
        },
        required = new[] { "materias" }
    };

    public async Task<EditalExtraidoDto> ExtrairDePdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default)
    {
        var pdfBytes = await NormalizadorEditalExtraido.ValidarELerPdfAsync(
            arquivoPdf,
            nomeArquivo,
            tamanhoBytes,
            cancellationToken);

        var gemini = ObterConfiguracaoGeminiValidada("PDF");
        var base64Pdf = Convert.ToBase64String(pdfBytes);
        var cargoFiltrado = NormalizarCargoAlvo(cargoAlvo);

        var instrucaoPdf = cargoFiltrado is not null
            ? $"Extraia o conteúdo programático deste edital em PDF EXCLUSIVAMENTE para o cargo \"{cargoFiltrado}\". Inclua apenas as matérias de conhecimentos básicos/comuns exigidas para esse cargo e os conhecimentos específicos desse cargo, ignorando matérias e conteúdos exclusivos de outros cargos. Informe também, se presentes, nome do concurso, cargo/órgão e banca."
            : "Extraia o conteúdo programático deste edital em PDF (matérias, siglas sugeridas, pesos de 1 a 5, tópicos e subtópicos) e, se presentes, nome do concurso, cargo/órgão e banca.";

        object[] partes =
        [
            new
            {
                inlineData = new
                {
                    mimeType = "application/pdf",
                    data = base64Pdf
                }
            },
            new
            {
                text = instrucaoPdf
            }
        ];

        return await ExecutarExtracaoAsync(gemini, partes, "PDF", cargoFiltrado is not null, cancellationToken);
    }

    public async Task<EditalExtraidoDto> ExtrairDeTextoAsync(
        string textoConteudoProgramatico,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(textoConteudoProgramatico))
        {
            throw new RegraNegocioException("Cole o texto do conteúdo programático antes de iniciar a extração.");
        }

        var gemini = iaOptions.Value.Gemini ?? new GeminiOptions();
        var limiteCaracteres = gemini.TamanhoMaximoTextoCaracteres > 0
            ? gemini.TamanhoMaximoTextoCaracteres
            : 200_000;

        if (textoConteudoProgramatico.Length > limiteCaracteres)
        {
            throw new RegraNegocioException(
                $"O texto colado excede o limite máximo suportado de {limiteCaracteres:N0} caracteres. Reduza o trecho ao conteúdo programático ou envie o edital em PDF.");
        }

        gemini = ObterConfiguracaoGeminiValidada("Texto");
        var cargoFiltrado = NormalizarCargoAlvo(cargoAlvo);

        var instrucaoTexto = cargoFiltrado is not null
            ? $"Extraia o conteúdo programático do texto abaixo EXCLUSIVAMENTE para o cargo \"{cargoFiltrado}\". Inclua apenas os conhecimentos básicos/comuns exigidos para esse cargo e seus conhecimentos específicos, descartando conteúdos exclusivos de outros cargos. Informe também, se presentes, nome do concurso, cargo/órgão e banca."
            : "Extraia o conteúdo programático do texto abaixo (matérias, siglas sugeridas, pesos de 1 a 5, tópicos e subtópicos) e, se presentes, nome do concurso, cargo/órgão e banca.";

        object[] partes =
        [
            new
            {
                text = $"""
                    {instrucaoTexto}

                    --- INÍCIO DO CONTEÚDO ---
                    {textoConteudoProgramatico.Trim()}
                    --- FIM DO CONTEÚDO ---
                    """
            }
        ];

        return await ExecutarExtracaoAsync(gemini, partes, "Texto", cargoFiltrado is not null, cancellationToken);
    }

    private static string? NormalizarCargoAlvo(string? cargoAlvo)
    {
        if (string.IsNullOrWhiteSpace(cargoAlvo))
        {
            return null;
        }

        var limpo = cargoAlvo.Trim();
        return limpo.Length == 0 ? null : NormalizadorEditalExtraido.Truncar(limpo, 150);
    }

    private GeminiOptions ObterConfiguracaoGeminiValidada(string origem)
    {
        var gemini = iaOptions.Value.Gemini ?? new GeminiOptions();
        if (string.IsNullOrWhiteSpace(gemini.ApiKey))
        {
            logger.LogError(
                "Extração de edital ({Origem}) via Gemini bloqueada: IA:Gemini:ApiKey não está configurada.",
                origem);

            throw new RegraNegocioException(
                "O serviço de extração por IA está indisponível por erro de configuração. Você pode continuar manualmente.");
        }

        return gemini;
    }

    private async Task<EditalExtraidoDto> ExecutarExtracaoAsync(
        GeminiOptions gemini,
        object[] partesUsuario,
        string origem,
        bool comFiltroCargo,
        CancellationToken cancellationToken)
    {
        var modelo = string.IsNullOrWhiteSpace(gemini.Modelo) ? "gemini-3.5-flash-lite" : gemini.Modelo.Trim();
        var maxOutputTokens = gemini.MaxOutputTokens > 0 ? gemini.MaxOutputTokens : 16_384;
        var cronometro = Stopwatch.StartNew();

        object generationConfig = modelo.Contains("2.5", StringComparison.OrdinalIgnoreCase)
            ? new
            {
                temperature = 0.1,
                maxOutputTokens,
                responseMimeType = "application/json",
                responseSchema = ResponseSchema,
                thinkingConfig = new { thinkingBudget = 0 }
            }
            : new
            {
                temperature = 0.1,
                maxOutputTokens,
                responseMimeType = "application/json",
                responseSchema = ResponseSchema
            };

        var payload = new
        {
            systemInstruction = new
            {
                parts = new object[]
                {
                    new { text = PromptSistema }
                }
            },
            contents = new object[]
            {
                new
                {
                    role = "user",
                    parts = partesUsuario
                }
            },
            generationConfig
        };

        var jsonPayload = JsonSerializer.Serialize(payload, JsonOptionsEscrita);
        var caminhoRelativo = $"models/{Uri.EscapeDataString(modelo)}:generateContent";

        using var requisicao = new HttpRequestMessage(HttpMethod.Post, caminhoRelativo)
        {
            Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Add("x-goog-api-key", gemini.ApiKey.Trim());

        var client = httpClientFactory.CreateClient(GeminiOptions.NomeHttpClient);

        HttpResponseMessage resposta;
        try
        {
            resposta = await client.SendAsync(requisicao, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            cronometro.Stop();
            logger.LogWarning(
                ex,
                "Timeout na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                cronometro.ElapsedMilliseconds);

            throw new RegraNegocioException(
                "A extração do edital excedeu o tempo limite. Tente novamente ou continue manualmente.");
        }
        catch (HttpRequestException ex)
        {
            cronometro.Stop();
            logger.LogWarning(
                ex,
                "Falha de comunicação HTTP na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Status: {StatusCode}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                ex.StatusCode,
                cronometro.ElapsedMilliseconds);

            throw new RegraNegocioException(
                "O serviço de extração por IA está temporariamente indisponível. Tente novamente em instantes ou continue manualmente.");
        }

        using (resposta)
        {
            string corpoResposta;
            try
            {
                corpoResposta = await resposta.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is TaskCanceledException or HttpRequestException or IOException)
            {
                cronometro.Stop();
                logger.LogWarning(
                    ex,
                    "Falha ao ler resposta da extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                    origem,
                    modelo,
                    cronometro.ElapsedMilliseconds);

                throw new RegraNegocioException(
                    "O serviço de extração por IA está temporariamente indisponível. Tente novamente em instantes ou continue manualmente.");
            }

            if (!resposta.IsSuccessStatusCode)
            {
                cronometro.Stop();
                TratarErroHttp(resposta.StatusCode, corpoResposta, modelo, origem, cronometro.ElapsedMilliseconds);
            }

            var resultado = InterpretarRespostaGemini(corpoResposta, modelo, origem, cronometro.ElapsedMilliseconds);
            cronometro.Stop();

            logger.LogInformation(
                "Extração de edital ({Origem}) via Gemini concluída com sucesso. Modelo: {Modelo}. FiltroCargo: {ComFiltroCargo}. Matérias: {TotalMaterias}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                comFiltroCargo,
                resultado.Materias.Count,
                cronometro.ElapsedMilliseconds);

            return resultado;
        }
    }

    private void TratarErroHttp(
        HttpStatusCode statusCode,
        string corpoResposta,
        string modelo,
        string origem,
        long duracaoMs)
    {
        var motivoCurto = ExtrairMensagemErroCurta(corpoResposta);

        if (statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            logger.LogError(
                "Erro de configuração/modelo ({StatusCode}) na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms. Motivo: {Motivo}.",
                (int)statusCode,
                origem,
                modelo,
                duracaoMs,
                motivoCurto);

            throw new RegraNegocioException(
                "O serviço de extração por IA está indisponível por erro de configuração. Você pode continuar manualmente.");
        }

        if (statusCode == HttpStatusCode.TooManyRequests)
        {
            logger.LogWarning(
                "Limite de cota/requisições (429) atingido na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                duracaoMs);

            throw new RegraNegocioException(
                "O serviço de extração atingiu o limite temporário de requisições. Aguarde alguns instantes ou continue manualmente.");
        }

        if (statusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge)
        {
            logger.LogWarning(
                "Requisição rejeitada ({StatusCode}) na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms. Motivo: {Motivo}.",
                (int)statusCode,
                origem,
                modelo,
                duracaoMs,
                motivoCurto);

            throw new RegraNegocioException(
                "Não foi possível processar o conteúdo enviado pela IA. Verifique o arquivo ou texto e tente novamente, ou continue manualmente.");
        }

        logger.LogWarning(
            "Erro HTTP ({StatusCode}) na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms. Motivo: {Motivo}.",
            (int)statusCode,
            origem,
            modelo,
            duracaoMs,
            motivoCurto);

        throw new RegraNegocioException(
            "O serviço de extração por IA está temporariamente indisponível. Tente novamente em instantes ou continue manualmente.");
    }

    private EditalExtraidoDto InterpretarRespostaGemini(
        string corpoResposta,
        string modelo,
        string origem,
        long duracaoMs)
    {
        if (string.IsNullOrWhiteSpace(corpoResposta))
        {
            logger.LogWarning(
                "Resposta vazia na extração de edital ({Origem}) via Gemini. Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                duracaoMs);

            throw new RegraNegocioException(
                "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
        }

        string? finishReason = null;
        string? textoEstruturado = null;

        try
        {
            using var documento = JsonDocument.Parse(corpoResposta);
            var raiz = documento.RootElement;

            if (raiz.TryGetProperty("promptFeedback", out var feedback) &&
                feedback.TryGetProperty("blockReason", out var blockReason) &&
                blockReason.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(blockReason.GetString()))
            {
                logger.LogWarning(
                    "Resposta bloqueada pelo Gemini ({BlockReason}) na extração de edital ({Origem}). Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                    blockReason.GetString(),
                    origem,
                    modelo,
                    duracaoMs);

                throw new RegraNegocioException(
                    "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
            }

            if (raiz.TryGetProperty("candidates", out var candidatos) &&
                candidatos.ValueKind == JsonValueKind.Array &&
                candidatos.GetArrayLength() > 0)
            {
                var primeiro = candidatos[0];

                if (primeiro.TryGetProperty("finishReason", out var motivoProp) &&
                    motivoProp.ValueKind == JsonValueKind.String)
                {
                    finishReason = motivoProp.GetString();
                }

                if (!string.IsNullOrWhiteSpace(finishReason) &&
                    !finishReason.Equals("STOP", StringComparison.OrdinalIgnoreCase) &&
                    !finishReason.Equals("MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogWarning(
                        "Extração de edital ({Origem}) encerrada com FinishReason={FinishReason}. Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                        origem,
                        finishReason,
                        modelo,
                        duracaoMs);

                    throw new RegraNegocioException(
                        "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
                }

                if (primeiro.TryGetProperty("content", out var conteudo) &&
                    conteudo.TryGetProperty("parts", out var partes) &&
                    partes.ValueKind == JsonValueKind.Array)
                {
                    var sb = new StringBuilder();
                    foreach (var parte in partes.EnumerateArray())
                    {
                        if (parte.TryGetProperty("text", out var textoProp) &&
                            textoProp.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(textoProp.GetString());
                        }
                    }

                    textoEstruturado = sb.ToString();
                }
            }
        }
        catch (RegraNegocioException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(
                ex,
                "Resposta do Gemini em JSON inválido na extração de edital ({Origem}). Modelo: {Modelo}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                duracaoMs);

            throw new RegraNegocioException(
                "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
        }

        if (string.IsNullOrWhiteSpace(textoEstruturado))
        {
            logger.LogWarning(
                "Gemini não retornou conteúdo textual estruturado na extração ({Origem}). Modelo: {Modelo}. FinishReason: {FinishReason}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                finishReason ?? "desconhecido",
                duracaoMs);

            throw new RegraNegocioException(
                "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
        }

        var jsonLimpo = RemoverCercaMarkdown(textoEstruturado);

        EditalBrutoExtraido? bruto;
        try
        {
            bruto = JsonSerializer.Deserialize<EditalBrutoExtraido>(jsonLimpo, JsonOptionsLeitura);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(
                ex,
                "JSON estruturado retornado pelo Gemini está malformado na extração ({Origem}). Modelo: {Modelo}. FinishReason: {FinishReason}. Duração: {DuracaoMs} ms.",
                origem,
                modelo,
                finishReason ?? "desconhecido",
                duracaoMs);

            throw new RegraNegocioException(
                "Não foi possível estruturar automaticamente o conteúdo deste edital. Você pode continuar manualmente.");
        }

        return NormalizadorEditalExtraido.Normalizar(bruto);
    }

    private static string RemoverCercaMarkdown(string texto)
    {
        var limpo = texto.Trim();
        if (!limpo.StartsWith("```", StringComparison.Ordinal))
        {
            return limpo;
        }

        var primeiraQuebra = limpo.IndexOf('\n');
        if (primeiraQuebra >= 0)
        {
            limpo = limpo[(primeiraQuebra + 1)..];
        }

        if (limpo.EndsWith("```", StringComparison.Ordinal))
        {
            limpo = limpo[..^3];
        }

        return limpo.Trim();
    }

    private static string ExtrairMensagemErroCurta(string corpoResposta)
    {
        if (string.IsNullOrWhiteSpace(corpoResposta))
        {
            return "sem corpo de resposta";
        }

        try
        {
            using var doc = JsonDocument.Parse(corpoResposta);
            if (doc.RootElement.TryGetProperty("error", out var erro) &&
                erro.TryGetProperty("message", out var mensagem) &&
                mensagem.ValueKind == JsonValueKind.String)
            {
                var texto = mensagem.GetString() ?? "erro desconhecido";
                return NormalizadorEditalExtraido.Truncar(texto, 200);
            }
        }
        catch (JsonException)
        {
            // Ignora corpo não-JSON em erro HTTP.
        }

        return "resposta de erro sem detalhe estruturado";
    }
}
