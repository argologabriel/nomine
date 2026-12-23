using System.Security.Claims;
using Microsoft.AspNetCore.Components;

namespace Nomine.Web.Components.Layout;

public partial class NavMenu : ComponentBase
{
    private static string ObterNomeUsuario(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.GivenName)
        ?? user.Identity?.Name
        ?? "Estudante";
}
