using Application.Common;
using Application.Dtos.ApplicationUser;
using Application.Dtos.Auth;

namespace Application.Interfaces;

public interface IAuthService
{
    Task<Result<ApplicationUserAuthenticateDto>> LoginAsync(LoginCommand command);
    Task<Result<ApplicationUserAuthenticateDto>> RegisterAsync(RegisterCommand command);
    Task<Result<ApplicationUserAuthenticateDto>> RefreshTokenAsync(RefreshTokenCommand command);
    Task<Result<ApplicationUserDto>> UpdateRole(string userId, string newRoles);
    Task<Result> LogoutAsync(Guid userId);
    Task<Result> RevokeTokenAsync(string token);
    Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<Result> ResetPasswordAsync(string email);
    Task<Result> ConfirmEmailAsync(string userId, string token);
    Task<Result<ApplicationUserDto>> ValidateTokenAsync(string token);
}