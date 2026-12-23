namespace Nomine.Web.Exceptions;

public sealed class AcessoNegadoException : Exception
{
    public AcessoNegadoException(string message = "Acesso negado.") : base(message)
    {
    }

    public AcessoNegadoException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
