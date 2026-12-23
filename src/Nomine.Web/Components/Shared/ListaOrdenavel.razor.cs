using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Nomine.Web.Components.Shared;

public partial class ListaOrdenavel : ComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public string CssClass { get; set; } = string.Empty;

    [Parameter]
    public bool Desabilitado { get; set; }

    [Parameter]
    public EventCallback<IReadOnlyList<int>> AoReordenar { get; set; }

    private ElementReference _containerRef;
    private IJSObjectReference? _moduloJs;
    private DotNetObjectReference<ListaOrdenavel>? _dotNetRef;
    private readonly string _instanciaId = Guid.NewGuid().ToString("N");
    private bool _inicializado;
    private bool _ultimoDesabilitado;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _moduloJs = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./js/listaOrdenavel.js");

            _dotNetRef = DotNetObjectReference.Create(this);
            _ultimoDesabilitado = Desabilitado;

            await _moduloJs.InvokeVoidAsync(
                "inicializar",
                _instanciaId,
                _containerRef,
                _dotNetRef,
                Desabilitado);

            _inicializado = true;
            return;
        }

        if (_inicializado && _moduloJs is not null && _ultimoDesabilitado != Desabilitado)
        {
            _ultimoDesabilitado = Desabilitado;
            await _moduloJs.InvokeVoidAsync("definirDesabilitado", _instanciaId, Desabilitado);
        }
    }

    [JSInvokable]
    public async Task AoReordenarAsync(int[] idsOrdenados)
    {
        if (Desabilitado || !AoReordenar.HasDelegate || idsOrdenados is null || idsOrdenados.Length == 0)
        {
            return;
        }

        await AoReordenar.InvokeAsync(idsOrdenados);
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

        _dotNetRef?.Dispose();
    }
}
