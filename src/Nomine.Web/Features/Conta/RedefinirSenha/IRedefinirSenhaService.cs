namespace Nomine.Web.Features.Conta.RedefinirSenha;

public interface IRedefinirSenhaService
{
    Task<RedefinirSenhaResponse> ExecutarAsync(RedefinirSenhaRequest request);
}
