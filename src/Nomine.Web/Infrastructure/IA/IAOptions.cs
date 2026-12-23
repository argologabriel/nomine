namespace Nomine.Web.Infrastructure.IA;

public sealed class IAOptions
{
    public const string Secao = "IA";
    public const string ProvedorMock = "Mock";
    public const string ProvedorGemini = "Gemini";

    public string Provedor { get; set; } = ProvedorMock;

    public GeminiOptions Gemini { get; set; } = new();
}

public sealed class GeminiOptions
{
    public const string NomeHttpClient = "Gemini";

    public string ApiKey { get; set; } = string.Empty;

    public string Modelo { get; set; } = "gemini-3.5-flash-lite";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    public int TimeoutSegundos { get; set; } = 90;

    public int TamanhoMaximoTextoCaracteres { get; set; } = 200_000;

    public int MaxOutputTokens { get; set; } = 16_384;
}
