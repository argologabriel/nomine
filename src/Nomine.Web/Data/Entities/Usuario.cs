using Microsoft.AspNetCore.Identity;

namespace Nomine.Web.Data.Entities;

public sealed class Usuario : IdentityUser
{
    public string Nome { get; set; } = string.Empty;
    public DateTime DataCriacaoUtc { get; set; } = DateTime.UtcNow;
    public PreferenciaEstudo? PreferenciaEstudo { get; set; }
}
