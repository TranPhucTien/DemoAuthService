using FluentValidation.Results;

namespace Application.Common.Exceptions;

public class ValidationException : Exception
{
    public IEnumerable<ValidationFailure> Errors { get; }

    public ValidationException() : base("One or more validation failures have occurred.")
    {
        Errors = new List<ValidationFailure>();
    }

    public ValidationException(IEnumerable<ValidationFailure> failures) : this()
    {
        Errors = failures;
    }

    public ValidationException(string propertyName, string errorMessage) : this()
    {
        Errors = new List<ValidationFailure> { new(propertyName, errorMessage) };
    }
}