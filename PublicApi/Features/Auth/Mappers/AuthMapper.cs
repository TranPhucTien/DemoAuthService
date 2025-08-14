using Application.Dtos.ApplicationUser;
using Application.Dtos.Auth;
using DemoAuthService.Features.Auth.Request;
using DemoAuthService.Features.Auth.Responses;

namespace DemoAuthService.Features.Auth.Mappers;

public static class AuthMapper
{
    public static LoginCommand ToLoginCommand(this LoginRequest request)
    {
        return new LoginCommand
        {
            Email = request.Email,
            Password = request.Password,
            RememberMe = request.RememberMe
        };
    }

    public static RegisterCommand ToRegisterCommand(this RegisterRequest request)
    {
        return new RegisterCommand
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            UserName = request.UserName,
            Password = request.Password,
            ConfirmPassword = request.ConfirmPassword
        };
    }

    public static AuthResponse ToAuthResponse(this ApplicationUserAuthenticateDto result)
    {
        if (result == null)
        {
            throw new ArgumentNullException(nameof(result), "result cannot be null");
        }

        return new AuthResponse
        {
            User = result.User,
            Token = result.Token,
        };
    }

    public static RefreshTokenCommand ToRefreshTokenCommand(this RefreshTokenRequest request)
    {
        return new RefreshTokenCommand
        {
            Token = request.Token,
            RefreshToken = request.RefreshToken
        };
    }

    public static TokenResponse ToTokenResponse(this ApplicationUserAuthenticateDto result)
    {
        return new TokenResponse
        {
            AccessToken = result.Token.AccessToken,
            RefreshToken = result.Token.RefreshToken,
            ExpiresAt = result.Token.ExpiresAt
        };
    }
}