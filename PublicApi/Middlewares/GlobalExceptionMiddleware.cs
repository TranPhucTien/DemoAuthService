using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common;
using Application.Common.Exceptions;
using DemoAuthService.Features.Common.Models.Response;

namespace PublicApi.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);

            if (context.Response.StatusCode == 404)
            {
                context.Response.ContentType = "application/json";

                var jwtJsonOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Converters = { new JsonStringEnumConverter(namingPolicy: null) }
                };


                var result = JsonSerializer.Serialize(ApiResponse.FailureResult(Error.NotFound("Resource not found.")),
                    jwtJsonOptions);
                await context.Response.WriteAsync(result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = exception switch
        {
            NotFoundException ex => CreateErrorResponse(
                HttpStatusCode.NotFound,
                ex.Message,
                ErrorType.NotFound),

            UnauthorizedException ex => CreateErrorResponse(
                HttpStatusCode.Unauthorized,
                ex.Message,
                ErrorType.Unauthorized),

            ForbiddenException ex => CreateErrorResponse(
                HttpStatusCode.Forbidden,
                ex.Message,
                ErrorType.Forbidden),

            ConflictException ex => CreateErrorResponse(
                HttpStatusCode.Conflict,
                ex.Message,
                ErrorType.Conflict),

            BadRequestException ex => CreateErrorResponse(
                HttpStatusCode.BadRequest,
                ex.Message,
                ErrorType.Failure),

            ValidationException ex => CreateValidationErrorResponse(ex),

            _ => CreateErrorResponse(
                HttpStatusCode.InternalServerError,
                _environment.IsDevelopment()
                    ? exception.Message
                    : "An internal server error occurred",
                ErrorType.Failure)
        };

        context.Response.StatusCode = (int)response.StatusCode;

        var jsonResponse = JsonSerializer.Serialize(response.ApiResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private static ErrorResponse CreateErrorResponse(
        HttpStatusCode statusCode,
        string message,
        ErrorType errorCode)
    {
        var error = errorCode switch
        {
            ErrorType.Failure => Error.Failure(message),
            ErrorType.Validation => Error.Validation(message),
            ErrorType.NotFound => Error.NotFound(message),
            ErrorType.Unauthorized => Error.Unauthorized(message),
            ErrorType.Forbidden => Error.Forbidden(message),
            ErrorType.Conflict => Error.Conflict(message),
            _ => throw new ArgumentOutOfRangeException(nameof(errorCode), errorCode, null)
        };

        var apiResponse = ApiResponse<object>.FailureResult(message, error);

        return new ErrorResponse(statusCode, apiResponse);
    }

    private static ErrorResponse CreateValidationErrorResponse(ValidationException ex)
    {
        var errors = ex.Errors.Select(error =>
            Error.Validation(error.ErrorMessage, error.PropertyName)).ToList();

        var apiResponse = ApiResponse<object>.FailureResult(
            "One or more validation errors occurred",
            errors);

        return new ErrorResponse(HttpStatusCode.BadRequest, apiResponse);
    }

    private record ErrorResponse(HttpStatusCode StatusCode, ApiResponse<object> ApiResponse);
}