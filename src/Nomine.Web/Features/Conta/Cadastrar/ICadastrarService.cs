namespace Nomine.Web.Features.Conta.Cadastrar;

public interface ICadastrarService
{
    Task<CadastrarResponse> ExecutarAsync(CadastrarRequest request);
}
