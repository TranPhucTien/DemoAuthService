using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common;
using DemoAuthService.Features.Common.Models.Response;
using Infrastructure.Configurations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace PublicApi.Extensions;

public static class JwtAuthenticationExtensions
{
    private const string JsonContentType = "application/json";

    private static readonly JsonSerializerOptions JwtJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtConfig = new JwtConfiguration();
        configuration.GetSection(JwtConfiguration.ConfigName).Bind(jwtConfig);

        services.AddAuthentication(ConfigureAuthenticationOptions)
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options => ConfigureJwtBearerOptions(options, configuration));

        services.AddAuthorization();

        return services;
    }

    private static void ConfigureAuthenticationOptions(AuthenticationOptions options)
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultSignOutScheme = JwtBearerDefaults.AuthenticationScheme;
    }

    private static void ConfigureJwtBearerOptions(JwtBearerOptions options, IConfiguration configuration)
    {
        var jwtConfig = new JwtConfiguration();
        configuration.GetSection(JwtConfiguration.ConfigName).Bind(jwtConfig);

        ValidateJwtConfiguration(jwtConfig);

        var key = Encoding.UTF8.GetBytes(jwtConfig.SecretKey);

        options.RequireHttpsMetadata = true;
        options.SaveToken = true;
        options.TokenValidationParameters = CreateTokenValidationParameters(jwtConfig, key);
        options.Events = CreateJwtBearerEvents();
    }

    private static TokenValidationParameters CreateTokenValidationParameters(JwtConfiguration jwtConfig, byte[] key)
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtConfig.Issuer,
            ValidAudience = jwtConfig.Audience,
            ClockSkew = TimeSpan.FromMinutes(1),
            IssuerSigningKey = new SymmetricSecurityKey(key),
            RequireExpirationTime = true,
            RequireSignedTokens = true
        };
    }

    private static JwtBearerEvents CreateJwtBearerEvents()
    {
        return new JwtBearerEvents
        {
            OnAuthenticationFailed = async context =>
            {
                await WriteErrorResponseAsync(context.Response,
                    StatusCodes.Status401Unauthorized,
                    Error.Unauthorized("Authentication failed. Invalid or expired token."));
            },
            OnChallenge = context =>
            {
                context.HandleResponse();
                return Task.CompletedTask;
            },
            OnForbidden = async context =>
            {
                await WriteErrorResponseAsync(context.Response,
                    StatusCodes.Status403Forbidden,
                    Error.Forbidden("Insufficient permissions to access this resource."));
            }
        };
    }

    private static async Task WriteErrorResponseAsync(HttpResponse response, int statusCode, Error error)
    {
        if (!response.HasStarted)
        {
            response.StatusCode = statusCode;
            response.ContentType = "application/json";
        }

        var result = ApiResponse.FailureResult(error);
        var json = JsonSerializer.Serialize(result, JwtJsonOptions);

        await response.WriteAsync(json);
    }

    private static void ValidateJwtConfiguration(JwtConfiguration jwtConfig)
    {
        if (string.IsNullOrWhiteSpace(jwtConfig.SecretKey))
            throw new InvalidOperationException("JWT SecretKey is not configured or is empty.");

        if (jwtConfig.SecretKey.Length < 32)
            throw new InvalidOperationException("JWT SecretKey must be at least 32 characters long.");

        if (string.IsNullOrWhiteSpace(jwtConfig.Issuer))
            throw new InvalidOperationException("JWT Issuer is not configured.");

        if (string.IsNullOrWhiteSpace(jwtConfig.Audience))
            throw new InvalidOperationException("JWT Audience is not configured.");
    }
}