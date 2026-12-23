namespace Nomine.Web.Features.Conta.EsqueciSenha;

public interface IEsqueciSenhaService
{
    Task<EsqueciSenhaResponse> ExecutarAsync(EsqueciSenhaRequest request, string baseUri);
}
