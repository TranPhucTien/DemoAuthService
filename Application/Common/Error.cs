using System.ComponentModel;

namespace Application.Common;

public record Error
{
    public string Code { get; init; }
    public string Detail { get; init; }
    public ErrorType Type { get; init; }

    public Error(string detail, string code, ErrorType type)
    {
        Detail = detail;
        Code = code;
        Type = type;
    }

    public static Error Failure(string detail, string code = "Failure") =>
        new(detail, code, ErrorType.Failure);

    public static Error Validation(string detail, string code = "Validation") =>
        new(detail, code, ErrorType.Validation);

    public static Error NotFound(string detail, string code = "NotFound") =>
        new(detail, code, ErrorType.NotFound);

    public static Error Unauthorized(string detail, string code = "Unauthorized") =>
        new(detail, code, ErrorType.Unauthorized);

    public static Error Forbidden(string detail, string code = "Forbidden") =>
        new(detail, code, ErrorType.Forbidden);

    public static Error Conflict(string detail, string code = "Conflict") =>
        new(detail, code, ErrorType.Conflict);
}


public enum ErrorType
{
    [Description("FAILURE")]
    Failure,

    [Description("VALIDATION_ERROR")]
    Validation,

    [Description("RESOURCE_NOT_FOUND")]
    NotFound,

    [Description("UNAUTHORIZED_ACCESS")]
    Unauthorized,

    [Description("ACCESS_FORBIDDEN")]
    Forbidden,

    [Description("RESOURCE_CONFLICT")]
    Conflict,
}