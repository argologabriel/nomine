namespace Nomine.Web.Infrastructure.IA;

public interface IExtratorEditalService
{
    public const long TamanhoMaximoPdfBytes = 10 * 1024 * 1024;

    Task<EditalExtraidoDto> ExtrairDePdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default);

    Task<EditalExtraidoDto> ExtrairDeTextoAsync(
        string textoConteudoProgramatico,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default);
}
