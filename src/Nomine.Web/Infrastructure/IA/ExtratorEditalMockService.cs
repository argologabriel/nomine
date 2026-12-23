using System.Text;
using System.Text.RegularExpressions;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Infrastructure.IA;

public sealed partial class ExtratorEditalMockService : IExtratorEditalService
{
    public async Task<EditalExtraidoDto> ExtrairDePdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        CancellationToken cancellationToken = default)
    {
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

        if (nomeArquivo.Contains("falha", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Delay(250, cancellationToken);
            throw new RegraNegocioException(
                "Não foi possível extrair automaticamente o conteúdo deste PDF. Você pode continuar manualmente.");
        }

        var cabecalho = new byte[5];
        var lidos = await arquivoPdf.ReadAsync(cabecalho.AsMemory(0, 5), cancellationToken);
        var assinatura = Encoding.ASCII.GetString(cabecalho, 0, lidos);

        if (lidos < 5 || !assinatura.Equals("%PDF-", StringComparison.Ordinal))
        {
            throw new RegraNegocioException(
                "O arquivo enviado não possui uma estrutura PDF válida. Você pode continuar manualmente.");
        }

        await Task.Delay(350, cancellationToken);

        var nomeBase = Path.GetFileNameWithoutExtension(nomeArquivo).Replace('_', ' ').Replace('-', ' ').Trim();
        var nomeSugerido = string.IsNullOrWhiteSpace(nomeBase) ? "Concurso Importado (PDF)" : nomeBase;

        return new EditalExtraidoDto(
            NomeConcursoSugerido: nomeSugerido,
            CargoOrgaoSugerido: "Analista / Cargo Geral",
            BancaSugerida: "CEBRASPE",
            Materias:
            [
                new MateriaExtraidaDto(
                    "Língua Portuguesa",
                    "LP",
                    4,
                    [
                        new TopicoExtraidoDto("Compreensão e interpretação de textos", ["Tipologia textual", "Coesão e coerência"]),
                        new TopicoExtraidoDto("Morfossintaxe", ["Emprego de classes de palavras", "Concordância verbal e nominal", "Crase"])
                    ]),
                new MateriaExtraidaDto(
                    "Direito Constitucional",
                    "DC",
                    5,
                    [
                        new TopicoExtraidoDto("Direitos e garantias fundamentais", ["Direitos individuais e coletivos", "Remédios constitucionais"]),
                        new TopicoExtraidoDto("Organização do Estado e dos Poderes", ["Administração Pública (Art. 37)", "Poder Executivo e Legislativo"])
                    ]),
                new MateriaExtraidaDto(
                    "Direito Administrativo",
                    "DA",
                    4,
                    [
                        new TopicoExtraidoDto("Atos administrativos", ["Requisitos e atributos", "Anulação e revogação"]),
                        new TopicoExtraidoDto("Licitações e contratos (Lei 14.133/2021)", ["Modalidades de licitação", "Dispensa e inexigibilidade"])
                    ]),
                new MateriaExtraidaDto(
                    "Raciocínio Lógico",
                    "RLM",
                    3,
                    [
                        new TopicoExtraidoDto("Estruturas lógicas e proposições", ["Tabela-verdade", "Equivalências e negações"]),
                        new TopicoExtraidoDto("Probabilidade e análise combinatória", [])
                    ])
            ]);
    }

    public async Task<EditalExtraidoDto> ExtrairDeTextoAsync(
        string textoConteudoProgramatico,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(textoConteudoProgramatico))
        {
            throw new RegraNegocioException("Cole o texto do conteúdo programático antes de iniciar a extração.");
        }

        if (textoConteudoProgramatico.Contains("SIMULAR_FALHA", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Delay(250, cancellationToken);
            throw new RegraNegocioException(
                "Não foi possível interpretar automaticamente o texto informado. Você pode continuar manualmente.");
        }

        await Task.Delay(250, cancellationToken);

        var linhas = textoConteudoProgramatico
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');

        var materias = new List<(string Nome, string Sigla, int Peso, List<(string Titulo, List<string> Subtopicos)> Topicos)>();

        foreach (var linhaBruta in linhas)
        {
            if (string.IsNullOrWhiteSpace(linhaBruta))
            {
                continue;
            }

            var recuada = linhaBruta.StartsWith("  ", StringComparison.Ordinal)
                || linhaBruta.StartsWith('\t');
            var texto = linhaBruta.Trim();

            if (EhCabecalhoMateria(texto, recuada))
            {
                var (nome, peso) = ExtrairNomeEPesoMateria(texto);
                if (!string.IsNullOrWhiteSpace(nome))
                {
                    materias.Add((nome, GerarSigla(nome), peso, []));
                }
                continue;
            }

            if (materias.Count == 0)
            {
                materias.Add(("Conhecimentos Gerais", "CG", 3, []));
            }

            var materiaAtual = materias[^1];
            var ehSubtopico = recuada
                || texto.StartsWith("- ", StringComparison.Ordinal)
                || texto.StartsWith("* ", StringComparison.Ordinal)
                || texto.StartsWith("• ", StringComparison.Ordinal)
                || RegexSubtopicoNumerado().IsMatch(texto);

            var tituloLimpo = LimparPrefixoItem(texto);
            if (string.IsNullOrWhiteSpace(tituloLimpo))
            {
                continue;
            }

            if (ehSubtopico && materiaAtual.Topicos.Count > 0)
            {
                materiaAtual.Topicos[^1].Subtopicos.Add(Truncar(tituloLimpo, 200));
            }
            else
            {
                materiaAtual.Topicos.Add((Truncar(tituloLimpo, 200), []));
            }
        }

        if (materias.Count == 0)
        {
            throw new RegraNegocioException(
                "Não foi possível identificar matérias ou tópicos no texto informado. Você pode continuar manualmente.");
        }

        var materiasDto = materias
            .Select(m => new MateriaExtraidaDto(
                Truncar(m.Nome, 120),
                Truncar(m.Sigla, 15),
                Math.Clamp(m.Peso, 1, 5),
                m.Topicos
                    .Select(t => new TopicoExtraidoDto(t.Titulo, t.Subtopicos))
                    .ToList()))
            .ToList();

        return new EditalExtraidoDto(
            NomeConcursoSugerido: null,
            CargoOrgaoSugerido: null,
            BancaSugerida: null,
            Materias: materiasDto);
    }

    private static bool EhCabecalhoMateria(string texto, bool recuada)
    {
        if (recuada)
        {
            return false;
        }

        if (texto.StartsWith('#')
            || texto.StartsWith("MATÉRIA:", StringComparison.OrdinalIgnoreCase)
            || texto.StartsWith("MATERIA:", StringComparison.OrdinalIgnoreCase)
            || texto.StartsWith("DISCIPLINA:", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (texto.EndsWith(':') && !char.IsDigit(texto[0]) && texto.Length <= 100)
        {
            return true;
        }

        var semPeso = RegexPesoMateria().Replace(texto, string.Empty).Trim();
        var letras = semPeso.Where(char.IsLetter).ToArray();
        return letras.Length >= 3
            && semPeso.Length <= 80
            && !char.IsDigit(semPeso[0])
            && !semPeso.StartsWith('-')
            && !semPeso.StartsWith('*')
            && letras.All(char.IsUpper);
    }

    private static (string Nome, int Peso) ExtrairNomeEPesoMateria(string texto)
    {
        var limpo = texto.TrimStart('#').Trim().TrimEnd(':').Trim();
        limpo = RegexPrefixoMateria().Replace(limpo, string.Empty).Trim();

        var peso = 3;
        var matchPeso = RegexPesoMateria().Match(limpo);
        if (matchPeso.Success && int.TryParse(matchPeso.Groups[1].Value, out var pesoEncontrado))
        {
            peso = Math.Clamp(pesoEncontrado, 1, 5);
            limpo = RegexPesoMateria().Replace(limpo, string.Empty).Trim();
        }

        return (limpo, peso);
    }

    private static string LimparPrefixoItem(string texto)
    {
        var limpo = texto.TrimStart('-', '*', '•').Trim();
        limpo = RegexNumeracao().Replace(limpo, string.Empty).Trim();
        return limpo;
    }

    private static string GerarSigla(string nome)
    {
        string[] ignorar = ["DE", "DA", "DO", "DAS", "DOS", "E", "EM", "A", "O", "AS", "OS", "PARA", "COM"];
        var palavras = nome
            .Split([' ', '-', '/', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant())
            .Where(p => p.Length > 0 && !ignorar.Contains(p))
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

    private static string Truncar(string valor, int max) =>
        valor.Length <= max ? valor : valor[..max].Trim();

    [GeneratedRegex(@"^(MAT[ÉE]RIA|DISCIPLINA)\s*:\s*", RegexOptions.IgnoreCase)]
    private static partial Regex RegexPrefixoMateria();

    [GeneratedRegex(@"\(\s*peso\s*[:=]?\s*(\d+)\s*\)", RegexOptions.IgnoreCase)]
    private static partial Regex RegexPesoMateria();

    [GeneratedRegex(@"^\d+\.\d+[\.\d]*\s*[-–.)]?\s*")]
    private static partial Regex RegexSubtopicoNumerado();

    [GeneratedRegex(@"^(\d+(\.\d+)*|[a-zA-Z])\s*[-–.)]\s*")]
    private static partial Regex RegexNumeracao();
}
