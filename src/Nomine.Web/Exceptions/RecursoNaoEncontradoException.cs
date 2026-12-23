namespace Nomine.Web.Exceptions;

public sealed class RecursoNaoEncontradoException : Exception
{
    public RecursoNaoEncontradoException(string message) : base(message)
    {
    }

    public RecursoNaoEncontradoException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
