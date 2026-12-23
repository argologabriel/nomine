using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Nomine.Web.Components.Shared;

public partial class GraficoChart : ComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter, EditorRequired]
    public string ConfiguracaoJson { get; set; } = string.Empty;

    [Parameter]
    public int AlturaPx { get; set; } = 300;

    [Parameter]
    public string AriaLabel { get; set; } = "Gráfico de desempenho";

    private ElementReference _canvasRef;
    private IJSObjectReference? _moduloJs;
    private readonly string _instanciaId = Guid.NewGuid().ToString("N");
    private bool _inicializado;
    private string? _ultimaConfiguracaoRenderizada;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (string.IsNullOrWhiteSpace(ConfiguracaoJson))
        {
            return;
        }

        if (firstRender)
        {
            _moduloJs = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./js/graficoChart.js");

            await _moduloJs.InvokeVoidAsync(
                "renderizar",
                _instanciaId,
                _canvasRef,
                ConfiguracaoJson);

            _inicializado = true;
            _ultimaConfiguracaoRenderizada = ConfiguracaoJson;
            return;
        }

        if (_inicializado
            && _moduloJs is not null
            && !string.Equals(_ultimaConfiguracaoRenderizada, ConfiguracaoJson, StringComparison.Ordinal))
        {
            await _moduloJs.InvokeVoidAsync(
                "renderizar",
                _instanciaId,
                _canvasRef,
                ConfiguracaoJson);

            _ultimaConfiguracaoRenderizada = ConfiguracaoJson;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_moduloJs is not null)
        {
            try
            {
                if (_inicializado)
                {
                    await _moduloJs.InvokeVoidAsync("destruir", _instanciaId);
                }

                await _moduloJs.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
        }
    }
}
