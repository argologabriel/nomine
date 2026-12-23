using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.IA;

namespace Nomine.Web.Features.Concursos.ImportarEdital;

public partial class ImportarEdital : ComponentBase
{
    [Inject]
    private IImportarEditalService ImportarEditalService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    private SalvarEditalImportadoRequest Rascunho { get; set; } = new();
    private ExtrairEditalTextoRequest TextoRequest { get; set; } = new();
    private IBrowserFile? ArquivoSelecionado { get; set; }

    private bool ModoEntradaPdf { get; set; } = true;
    private bool EmRevisao { get; set; }
    private bool Extraindo { get; set; }
    private bool Salvando { get; set; }
    private bool ExibirFallbackManual { get; set; }
    private bool CargoObrigatorioPendente { get; set; }
    private int IndiceMesclarOrigem { get; set; }
    private int IndiceMesclarDestino { get; set; } = 1;
    private string? MensagemErro { get; set; }
    private string? MensagemInfo { get; set; }

    private void AlterarModoEntrada(bool usarPdf)
    {
        ModoEntradaPdf = usarPdf;
        CargoObrigatorioPendente = false;
        LimparAlertas();
    }

    private void AoAlterarCargoOrgao()
    {
        if (CargoObrigatorioPendente && !string.IsNullOrWhiteSpace(Rascunho.CargoOrgao))
        {
            CargoObrigatorioPendente = false;
            MensagemErro = null;
        }
    }

    private void AoSelecionarArquivo(InputFileChangeEventArgs args)
    {
        LimparAlertas();
        var arquivo = args.File;

        if (!arquivo.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            ArquivoSelecionado = null;
            MensagemErro = "Envie um arquivo no formato PDF (.pdf).";
            return;
        }

        if (arquivo.Size <= 0)
        {
            ArquivoSelecionado = null;
            MensagemErro = "O arquivo PDF selecionado está vazio.";
            return;
        }

        if (arquivo.Size > IExtratorEditalService.TamanhoMaximoPdfBytes)
        {
            ArquivoSelecionado = null;
            MensagemErro = "O arquivo PDF excede o limite máximo de 10 MB.";
            return;
        }

        ArquivoSelecionado = arquivo;
    }

    private async Task ExtrairDePdfAsync()
    {
        LimparAlertas();

        if (string.IsNullOrWhiteSpace(Rascunho.CargoOrgao))
        {
            CargoObrigatorioPendente = true;
            MensagemErro = "Informe o campo Cargo / Órgão antes de extrair o PDF para que a IA filtre apenas as matérias do seu cargo.";
            return;
        }

        if (ArquivoSelecionado is null)
        {
            MensagemErro = "Selecione um arquivo PDF válido antes de extrair.";
            return;
        }

        if (ArquivoSelecionado.Size > IExtratorEditalService.TamanhoMaximoPdfBytes)
        {
            MensagemErro = "O arquivo PDF excede o limite máximo de 10 MB.";
            return;
        }

        Extraindo = true;
        try
        {
            await using var stream = ArquivoSelecionado.OpenReadStream(IExtratorEditalService.TamanhoMaximoPdfBytes);
            var resultado = await ImportarEditalService.ExtrairDePdfAsync(
                stream,
                ArquivoSelecionado.Name,
                ArquivoSelecionado.Size,
                Rascunho.CargoOrgao);

            AplicarRascunhoExtraido(resultado);
            EmRevisao = true;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
            ExibirFallbackManual = true;
        }
        catch (IOException)
        {
            MensagemErro = "Não foi possível ler o arquivo PDF enviado (verifique o limite de 10 MB). Você pode continuar manualmente.";
            ExibirFallbackManual = true;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Extraindo = false;
        }
    }

    private async Task ExtrairDeTextoAsync()
    {
        LimparAlertas();

        if (string.IsNullOrWhiteSpace(TextoRequest.TextoConteudoProgramatico))
        {
            MensagemErro = "Cole o texto do conteúdo programático antes de iniciar a extração.";
            return;
        }

        Extraindo = true;
        try
        {
            TextoRequest.CargoAlvo = Rascunho.CargoOrgao;
            var resultado = await ImportarEditalService.ExtrairDeTextoAsync(TextoRequest);
            AplicarRascunhoExtraido(resultado);
            EmRevisao = true;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
            ExibirFallbackManual = true;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Extraindo = false;
        }
    }

    private void ContinuarManualmente()
    {
        LimparAlertas();

        if (Rascunho.Materias.Count == 0)
        {
            Rascunho.Materias.Add(new MateriaImportadaRequest
            {
                Peso = 3,
                Topicos = [new TopicoImportadoRequest()]
            });
        }

        EmRevisao = true;
        MensagemInfo = "Modo manual ativado: ajuste os dados do concurso e monte suas matérias, tópicos e subtópicos.";
    }

    private void VoltarParaEntrada()
    {
        LimparAlertas();
        EmRevisao = false;
    }

    private void AplicarRascunhoExtraido(EditalRascunhoResponse extraido)
    {
        if (string.IsNullOrWhiteSpace(Rascunho.Nome) && !string.IsNullOrWhiteSpace(extraido.NomeConcursoSugerido))
        {
            Rascunho.Nome = extraido.NomeConcursoSugerido;
        }

        if (string.IsNullOrWhiteSpace(Rascunho.CargoOrgao) && !string.IsNullOrWhiteSpace(extraido.CargoOrgaoSugerido))
        {
            Rascunho.CargoOrgao = extraido.CargoOrgaoSugerido;
        }

        if (string.IsNullOrWhiteSpace(Rascunho.Banca) && !string.IsNullOrWhiteSpace(extraido.BancaSugerida))
        {
            Rascunho.Banca = extraido.BancaSugerida;
        }

        Rascunho.Materias = extraido.Materias
            .Select(m => new MateriaImportadaRequest
            {
                Nome = m.Nome,
                Sigla = m.Sigla,
                Peso = m.Peso,
                Topicos = m.Topicos
                    .Select(t => new TopicoImportadoRequest
                    {
                        Titulo = t.Titulo,
                        Subtopicos = t.Subtopicos
                            .Select(s => new SubtopicoImportadoRequest { Titulo = s })
                            .ToList()
                    })
                    .ToList()
            })
            .ToList();

        AjustarIndicesMesclagem();
    }

    private void AdicionarMateria()
    {
        Rascunho.Materias.Add(new MateriaImportadaRequest { Peso = 3 });
        AjustarIndicesMesclagem();
    }

    private void RemoverMateria(int indiceMateria)
    {
        if (indiceMateria >= 0 && indiceMateria < Rascunho.Materias.Count)
        {
            Rascunho.Materias.RemoveAt(indiceMateria);
            AjustarIndicesMesclagem();
        }
    }

    private void AdicionarTopico(int indiceMateria)
    {
        if (indiceMateria >= 0 && indiceMateria < Rascunho.Materias.Count)
        {
            Rascunho.Materias[indiceMateria].Topicos.Add(new TopicoImportadoRequest());
        }
    }

    private void RemoverTopico(int indiceMateria, int indiceTopico)
    {
        if (indiceMateria >= 0 && indiceMateria < Rascunho.Materias.Count)
        {
            var topicos = Rascunho.Materias[indiceMateria].Topicos;
            if (indiceTopico >= 0 && indiceTopico < topicos.Count)
            {
                topicos.RemoveAt(indiceTopico);
            }
        }
    }

    private void AdicionarSubtopico(int indiceMateria, int indiceTopico)
    {
        if (indiceMateria >= 0 && indiceMateria < Rascunho.Materias.Count)
        {
            var topicos = Rascunho.Materias[indiceMateria].Topicos;
            if (indiceTopico >= 0 && indiceTopico < topicos.Count)
            {
                topicos[indiceTopico].Subtopicos.Add(new SubtopicoImportadoRequest());
            }
        }
    }

    private void RemoverSubtopico(int indiceMateria, int indiceTopico, int indiceSubtopico)
    {
        if (indiceMateria >= 0 && indiceMateria < Rascunho.Materias.Count)
        {
            var topicos = Rascunho.Materias[indiceMateria].Topicos;
            if (indiceTopico >= 0 && indiceTopico < topicos.Count)
            {
                var subtopicos = topicos[indiceTopico].Subtopicos;
                if (indiceSubtopico >= 0 && indiceSubtopico < subtopicos.Count)
                {
                    subtopicos.RemoveAt(indiceSubtopico);
                }
            }
        }
    }

    private void MesclarMaterias()
    {
        LimparAlertas();

        if (IndiceMesclarOrigem == IndiceMesclarDestino)
        {
            MensagemErro = "Selecione duas matérias diferentes para mesclar.";
            return;
        }

        if (IndiceMesclarOrigem < 0 || IndiceMesclarOrigem >= Rascunho.Materias.Count ||
            IndiceMesclarDestino < 0 || IndiceMesclarDestino >= Rascunho.Materias.Count)
        {
            MensagemErro = "Seleção inválida para mesclagem de matérias.";
            return;
        }

        var origem = Rascunho.Materias[IndiceMesclarOrigem];
        var destino = Rascunho.Materias[IndiceMesclarDestino];

        destino.Topicos.AddRange(origem.Topicos);
        Rascunho.Materias.RemoveAt(IndiceMesclarOrigem);
        AjustarIndicesMesclagem();

        MensagemInfo = $"Os tópicos de \"{origem.Nome}\" foram incorporados em \"{destino.Nome}\".";
    }

    private async Task SalvarEditalAsync()
    {
        LimparAlertas();
        Salvando = true;
        var salvo = false;

        try
        {
            await ImportarEditalService.SalvarAsync(Rascunho);
            salvo = true;
        }
        catch (RegraNegocioException ex)
        {
            MensagemErro = ex.Message;
        }
        catch (AcessoNegadoException ex)
        {
            MensagemErro = ex.Message;
        }
        finally
        {
            Salvando = false;
        }

        if (salvo)
        {
            NavigationManager.NavigateTo("/edital", forceLoad: true);
        }
    }

    private void AjustarIndicesMesclagem()
    {
        IndiceMesclarOrigem = 0;
        IndiceMesclarDestino = Rascunho.Materias.Count > 1 ? 1 : 0;
    }

    private void LimparAlertas()
    {
        MensagemErro = null;
        MensagemInfo = null;
        ExibirFallbackManual = false;
        CargoObrigatorioPendente = false;
    }

    private static string FormatarTamanho(long bytes)
    {
        var mb = bytes / (1024d * 1024d);
        return mb >= 1d ? $"{mb:0.##} MB" : $"{bytes / 1024d:0.#} KB";
    }
}
