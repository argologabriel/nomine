using Microsoft.AspNetCore.Components;
using Nomine.Web.Exceptions;
using Nomine.Web.Features.Concursos.ListarConcursos;

namespace Nomine.Web.Components.Layout;

public partial class ConcursoAtivoBadge : ComponentBase
{
    [Inject]
    private IListarConcursosService ConcursosService { get; set; } = default!;

    private ConcursoAtivoResponse? ConcursoAtivo { get; set; }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            ConcursoAtivo = await ConcursosService.ObterAtivoAsync();
        }
        catch (AcessoNegadoException)
        {
            ConcursoAtivo = null;
        }
    }
}
