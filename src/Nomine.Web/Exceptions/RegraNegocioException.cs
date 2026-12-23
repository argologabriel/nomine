namespace Nomine.Web.Exceptions;

public sealed class RegraNegocioException : Exception
{
    public RegraNegocioException(string message) : base(message)
    {
    }

    public RegraNegocioException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
