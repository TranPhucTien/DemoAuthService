using Application.Common;
using DemoAuthService.Features.Common.Models.Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PublicApi.Extensions;

public static class ApiExtensions
{
    public static IServiceCollection AddApiConfiguration(this IServiceCollection services)
    {
        services.AddCustomModelValidation();
        
        return services;
    }

    public static IServiceCollection AddCustomModelValidation(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var validationErrors = ExtractValidationErrors(context.ModelState);

                var apiResponse = ApiResponse.FailureResult(
                    message: "One or more validation errors occurred",
                    errors: validationErrors
                );

                return new BadRequestObjectResult(apiResponse)
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            };
        });
        
        return services;
    }

    private static List<Error> ExtractValidationErrors(ModelStateDictionary modelState)
    {
        var errors = new List<Error>();

        foreach (var (fieldName, modelStateEntry) in modelState)
        {
            foreach (var error in modelStateEntry.Errors)
            {
                var errorCode = GenerateErrorCode(fieldName);

                var detail = string.IsNullOrEmpty(error.ErrorMessage)
                    ? $"Invalid value for field '{fieldName}'"
                    : error.ErrorMessage;

                errors.Add(Error.Validation(detail, errorCode));
            }
        }

        return errors;
    }

    private static string GenerateErrorCode(string fieldName)
    {
        var specialChars = "!@#$%^&*()_+-=~`[]{}|\\;:'\",.<>?/".ToCharArray();

        var normalizedField = fieldName
            .Replace("[", "_")
            .Replace("]", "_")
            .Replace(".", "_")
            .ToUpperInvariant()
            .Trim(specialChars);

        return $"{normalizedField}_INVALID";
    }
}