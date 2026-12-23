using System.Text;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Infrastructure.IA;

internal sealed class EditalBrutoExtraido
{
    public string? NomeConcursoSugerido { get; set; }
    public string? CargoOrgaoSugerido { get; set; }
    public string? BancaSugerida { get; set; }
    public List<MateriaBrutaExtraida>? Materias { get; set; }
}

internal sealed class MateriaBrutaExtraida
{
    public string? Nome { get; set; }
    public string? Sigla { get; set; }
    public int? Peso { get; set; }
    public List<TopicoBrutoExtraido>? Topicos { get; set; }
}

internal sealed class TopicoBrutoExtraido
{
    public string? Titulo { get; set; }
    public List<string?>? Subtopicos { get; set; }
}

internal static class NormalizadorEditalExtraido
{
    private const int MinNomeConcurso = 2;
    private const int MaxNomeConcurso = 150;
    private const int MinCargoOrgao = 2;
    private const int MaxCargoOrgao = 150;
    private const int MaxBanca = 100;
    private const int MaxNomeMateria = 120;
    private const int MaxSiglaMateria = 15;
    private const int MaxTituloTopico = 200;
    private const int PesoPadrao = 3;
    private const int PesoMinimo = 1;
    private const int PesoMaximo = 5;

    private static readonly string[] PalavrasIgnoradasSigla =
        ["DE", "DA", "DO", "DAS", "DOS", "E", "EM", "A", "O", "AS", "OS", "PARA", "COM"];

    public static async Task<byte[]> ValidarELerPdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arquivoPdf);

        if (string.IsNullOrWhiteSpace(nomeArquivo) ||
            !nomeArquivo.Trim().EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            throw new RegraNegocioException("Envie um arquivo no formato PDF (.pdf).");
        }

        if (tamanhoBytes <= 0)
        {
            throw new RegraNegocioException("O arquivo PDF enviado está vazio.");
        }

        if (tamanhoBytes > IExtratorEditalService.TamanhoMaximoPdfBytes)
        {
            throw new RegraNegocioException("O arquivo PDF excede o limite máximo de 10 MB.");
        }

        var capacidadeInicial = (int)Math.Min(tamanhoBytes, IExtratorEditalService.TamanhoMaximoPdfBytes);
        using var memoria = new MemoryStream(capacidadeInicial);
        var buffer = new byte[81_920];
        long totalLido = 0;

        while (true)
        {
            var bytesLidos = await arquivoPdf.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (bytesLidos == 0)
            {
                break;
            }

            totalLido += bytesLidos;
            if (totalLido > IExtratorEditalService.TamanhoMaximoPdfBytes)
            {
                throw new RegraNegocioException("O arquivo PDF excede o limite máximo de 10 MB.");
            }

            memoria.Write(buffer, 0, bytesLidos);
        }

        if (totalLido == 0)
        {
            throw new RegraNegocioException("O arquivo PDF enviado está vazio.");
        }

        var bytes = memoria.ToArray();
        if (bytes.Length < 5 || !Encoding.ASCII.GetString(bytes, 0, 5).Equals("%PDF-", StringComparison.Ordinal))
        {
            throw new RegraNegocioException(
                "O arquivo enviado não possui uma estrutura PDF válida. Você pode continuar manualmente.");
        }

        return bytes;
    }

    public static EditalExtraidoDto Normalizar(EditalBrutoExtraido? bruto)
    {
        if (bruto?.Materias is null || bruto.Materias.Count == 0)
        {
            throw new RegraNegocioException(
                "Não foi possível identificar matérias ou tópicos no conteúdo enviado. Você pode continuar manualmente.");
        }

        var nomeConcurso = NormalizarMetadadoComMinimo(bruto.NomeConcursoSugerido, MinNomeConcurso, MaxNomeConcurso);
        var cargoOrgao = NormalizarMetadadoComMinimo(bruto.CargoOrgaoSugerido, MinCargoOrgao, MaxCargoOrgao);
        var banca = NormalizarTextoOpcional(bruto.BancaSugerida, MaxBanca);

        var materias = new List<MateriaExtraidaDto>();

        foreach (var materiaBruta in bruto.Materias)
        {
            if (materiaBruta is null)
            {
                continue;
            }

            var nome = NormalizarTextoOpcional(materiaBruta.Nome, MaxNomeMateria);
            if (string.IsNullOrWhiteSpace(nome))
            {
                continue;
            }

            var siglaLimpa = NormalizarTextoOpcional(materiaBruta.Sigla, MaxSiglaMateria)?.ToUpperInvariant();
            var sigla = string.IsNullOrWhiteSpace(siglaLimpa)
                ? Truncar(GerarSigla(nome), MaxSiglaMateria)
                : siglaLimpa;

            var peso = materiaBruta.Peso is null or <= 0
                ? PesoPadrao
                : Math.Clamp(materiaBruta.Peso.Value, PesoMinimo, PesoMaximo);

            var topicos = new List<TopicoExtraidoDto>();

            if (materiaBruta.Topicos is not null)
            {
                foreach (var topicoBruto in materiaBruta.Topicos)
                {
                    if (topicoBruto is null)
                    {
                        continue;
                    }

                    var tituloTopico = NormalizarTextoOpcional(topicoBruto.Titulo, MaxTituloTopico);
                    if (string.IsNullOrWhiteSpace(tituloTopico))
                    {
                        continue;
                    }

                    var subtopicos = new List<string>();
                    if (topicoBruto.Subtopicos is not null)
                    {
                        foreach (var subBruto in topicoBruto.Subtopicos)
                        {
                            var tituloSub = NormalizarTextoOpcional(subBruto, MaxTituloTopico);
                            if (!string.IsNullOrWhiteSpace(tituloSub))
                            {
                                subtopicos.Add(tituloSub);
                            }
                        }
                    }

                    topicos.Add(new TopicoExtraidoDto(tituloTopico, subtopicos));
                }
            }

            materias.Add(new MateriaExtraidaDto(nome, sigla, peso, topicos));
        }

        if (materias.Count == 0)
        {
            throw new RegraNegocioException(
                "Não foi possível identificar matérias ou tópicos no conteúdo enviado. Você pode continuar manualmente.");
        }

        return new EditalExtraidoDto(
            NomeConcursoSugerido: nomeConcurso,
            CargoOrgaoSugerido: cargoOrgao,
            BancaSugerida: banca,
            Materias: materias);
    }

    public static string GerarSigla(string nome)
    {
        var palavras = nome
            .Split([' ', '-', '/', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant())
            .Where(p => p.Length > 0 && !PalavrasIgnoradasSigla.Contains(p))
            .ToList();

        if (palavras.Count == 0)
        {
            return "MAT";
        }

        if (palavras.Count == 1)
        {
            return palavras[0][..Math.Min(4, palavras[0].Length)];
        }

        var iniciais = string.Concat(palavras.Take(5).Select(p => p[0]));
        return iniciais.Length >= 2 ? iniciais : palavras[0][..Math.Min(3, palavras[0].Length)];
    }

    public static string Truncar(string valor, int max) =>
        valor.Length <= max ? valor : valor[..max].Trim();

    private static string? NormalizarTextoOpcional(string? valor, int max)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var limpo = valor.Trim();
        return limpo.Length == 0 ? null : Truncar(limpo, max);
    }

    private static string? NormalizarMetadadoComMinimo(string? valor, int min, int max)
    {
        var normalizado = NormalizarTextoOpcional(valor, max);
        return normalizado is not null && normalizado.Length >= min ? normalizado : null;
    }
}
