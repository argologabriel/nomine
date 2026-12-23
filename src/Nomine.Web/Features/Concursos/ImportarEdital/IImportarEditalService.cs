namespace Nomine.Web.Features.Concursos.ImportarEdital;

public interface IImportarEditalService
{
    Task<EditalRascunhoResponse> ExtrairDePdfAsync(
        Stream arquivoPdf,
        string nomeArquivo,
        long tamanhoBytes,
        string? cargoAlvo = null,
        CancellationToken cancellationToken = default);

    Task<EditalRascunhoResponse> ExtrairDeTextoAsync(
        ExtrairEditalTextoRequest request,
        CancellationToken cancellationToken = default);

    Task<ConcursoImportadoResponse> SalvarAsync(
        SalvarEditalImportadoRequest request,
        CancellationToken cancellationToken = default);
}
