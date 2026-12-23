namespace Nomine.Web.Infrastructure.Autenticacao;

public interface IUsuarioAtualService
{
    Task<string> ObterUsuarioIdObrigatorioAsync();
    Task<string> ObterNomeExibicaoAsync();
}
