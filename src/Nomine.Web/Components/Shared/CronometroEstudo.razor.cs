using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Nomine.Web.Components.Shared;

public partial class CronometroEstudo : ComponentBase, IAsyncDisposable
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public int MetaMinutos { get; set; } = 30;

    [Parameter]
    public string ChavePersistencia { get; set; } = "padrao";

    [Parameter]
    public EventCallback<int> AoFinalizarComMinutos { get; set; }

    private ElementReference _containerRef;
    private IJSObjectReference? _moduloJs;
    private readonly string _instanciaId = Guid.NewGuid().ToString("N");
    private bool _inicializado;
    private int _ultimaMetaMinutos;
    private string _ultimaChavePersistencia = string.Empty;

    private string ChaveCompleta => $"nomine:cronometro:{ChavePersistencia}";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _moduloJs = await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./js/cronometroEstudo.js");

            _ultimaMetaMinutos = MetaMinutos;
            _ultimaChavePersistencia = ChaveCompleta;

            await _moduloJs.InvokeVoidAsync(
                "inicializar",
                _instanciaId,
                _containerRef,
                MetaMinutos,
                ChaveCompleta);

            _inicializado = true;
            return;
        }

        if (_inicializado && _moduloJs is not null)
        {
            if (_ultimaMetaMinutos != MetaMinutos || !string.Equals(_ultimaChavePersistencia, ChaveCompleta, StringComparison.Ordinal))
            {
                _ultimaMetaMinutos = MetaMinutos;
                _ultimaChavePersistencia = ChaveCompleta;

                await _moduloJs.InvokeVoidAsync(
                    "atualizarConfiguracao",
                    _instanciaId,
                    MetaMinutos,
                    ChaveCompleta);
            }
            else
            {
                await _moduloJs.InvokeVoidAsync("sincronizarDom", _instanciaId);
            }
        }
    }

    private async Task FinalizarEUsarTempoAsync()
    {
        if (!_inicializado || _moduloJs is null)
        {
            return;
        }

        var segundos = await _moduloJs.InvokeAsync<int>("finalizar", _instanciaId);
        if (segundos <= 0)
        {
            return;
        }

        var minutos = Math.Max(1, (int)Math.Round(segundos / 60.0, MidpointRounding.AwayFromZero));

        if (AoFinalizarComMinutos.HasDelegate)
        {
            await AoFinalizarComMinutos.InvokeAsync(minutos);
        }
    }

    private static string FormatarMeta(int minutos)
    {
        var horas = minutos / 60;
        var resto = minutos % 60;
        return horas switch
        {
            0 => $"{resto} min",
            > 0 when resto == 0 => $"{horas}h",
            _ => $"{horas}h {resto:00}min"
        };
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
