using Application.Common;

namespace DemoAuthService.Features.Common.Models.Response;

public record ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IReadOnlyList<Error> Errors { get; init; } = new List<Error>();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse<T> SuccessResult(T data, string message = "Success")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    public static ApiResponse<T> FailureResult(string message, IEnumerable<Error>? errors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Errors = errors?.ToList() ?? []
        };
    }

    public static ApiResponse<T> FailureResult(IEnumerable<Error>? errors)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = "An error occurred",
            Errors = errors?.ToList() ?? []
        };
    }

    public static ApiResponse<T> FailureResult(string message, Error? error = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Errors = error is not null ? [error] : new List<Error>()
        };
    }

    public static ApiResponse<T> FailureResult(Error? error)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = "An error occurred",
            Errors = error is not null ? [error] : new List<Error>()
        };
    }
}

public record ApiResponse
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<Error> Errors { get; init; } = new List<Error>();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse SuccessResult(string message = "Success")
    {
        return new ApiResponse
        {
            Success = true,
            Message = message
        };
    }

    public static ApiResponse FailureResult(string message, IEnumerable<Error>? errors = null)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Errors = errors?.ToList() ?? []
        };
    }

    public static ApiResponse FailureResult(IEnumerable<Error>? errors)
    {
        return new ApiResponse
        {
            Success = false,
            Message = "An error occurred",
            Errors = errors?.ToList() ?? []
        };
    }

    public static ApiResponse FailureResult(string message, Error? error = null)
    {
        return new ApiResponse
        {
            Success = false,
            Message = message,
            Errors = error is not null ? [error] : new List<Error>()
        };
    }

    public static ApiResponse FailureResult(Error? error)
    {
        return new ApiResponse
        {
            Success = false,
            Message = "An error occurred",
            Errors = error is not null ? [error] : new List<Error>()
        };
    }
}