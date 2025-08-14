namespace Domain.Exceptions;

public class InvalidJwtTokenException : Exception
{
    public InvalidJwtTokenException()
        : base("The provided JWT token is invalid or has expired.")
    {
    }

    public InvalidJwtTokenException(string message)
        : base(message)
    {
    }

    public InvalidJwtTokenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}