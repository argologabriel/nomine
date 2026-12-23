using Microsoft.AspNetCore.Identity;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.Sair;

public sealed class SairService(SignInManager<Usuario> signInManager) : ISairService
{
    public Task ExecutarAsync() => signInManager.SignOutAsync();
}
