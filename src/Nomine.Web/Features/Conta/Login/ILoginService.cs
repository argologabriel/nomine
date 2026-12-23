namespace Nomine.Web.Features.Conta.Login;

public interface ILoginService
{
    Task<LoginResponse> ExecutarAsync(LoginRequest request, string? returnUrl);
}
