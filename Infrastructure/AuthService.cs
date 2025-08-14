using System.Security.Claims;
using Application.Common;
using Application.Dtos.ApplicationUser;
using Application.Dtos.Auth;
using Application.Interfaces;
using Application.Mappers;
using Ardalis.GuardClauses;
using Domain.Constants;
using Domain.Entities;
using Infrastructure.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtService _jwtService;
    private readonly JwtConfiguration _jwtConfig;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtService jwtService,
        IOptions<JwtConfiguration> jwtConfigOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _jwtConfig = jwtConfigOptions.Value ?? throw new ArgumentNullException(nameof(jwtConfigOptions));
    }

    public async Task<Result<ApplicationUserAuthenticateDto>> LoginAsync(LoginCommand command)
    {
        Guard.Against.Null(command, nameof(command));

        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null || !user.IsActive)
        {
            return Result<ApplicationUserAuthenticateDto>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidCredentials));
        }

        var signInResult = await ValidateUserCredentialsAsync(user, command.Password);
        if (signInResult.IsFailure)
        {
            return signInResult;
        }

        var authResult = await GenerateAuthenticationTokensAsync(user);
        await UpdateUserRefreshTokenAsync(user, authResult.Token.RefreshToken!);

        return Result<ApplicationUserAuthenticateDto>.Success(authResult);
    }

    public async Task<Result<ApplicationUserAuthenticateDto>> RegisterAsync(RegisterCommand command)
    {
        Guard.Against.Null(command, nameof(command));

        var validateResult = await ValidateUserRegistrationAsync(command);

        if (validateResult.IsFailure)
        {
            return validateResult;
        }

        var user = new ApplicationUser
        {
            UserName = command.UserName,
            Email = command.Email,
            FirstName = command.FirstName,
            LastName = command.LastName,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var createResult = await CreateUserWithPasswordAsync(user, command.Password);

        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => Error.Validation(e.Description)).ToList();
            return Result<ApplicationUserAuthenticateDto>.Failure(errors);
        }

        await AssignDefaultRoleAsync(user);

        var authResult = await GenerateAuthenticationTokensAsync(user);
        await UpdateUserRefreshTokenAsync(user, authResult.Token.RefreshToken!);

        return Result<ApplicationUserAuthenticateDto>.Success(authResult);
    }

    public async Task<Result<ApplicationUserAuthenticateDto>> RefreshTokenAsync(RefreshTokenCommand command)
    {
        Guard.Against.Null(command, nameof(command));
        Guard.Against.NullOrWhiteSpace(command.Token, nameof(command.Token));
        Guard.Against.NullOrWhiteSpace(command.RefreshToken, nameof(command.RefreshToken));

        var validateResult = await ValidateRefreshTokenRequestAsync(command);
        if (validateResult.IsFailure)
        {
            return validateResult.Failure<ApplicationUserAuthenticateDto>();
        }

        var user = validateResult.Data;

        var authResult = await GenerateAuthenticationTokensAsync(user);
        await UpdateUserRefreshTokenAsync(user, authResult.Token.RefreshToken!);

        return Result<ApplicationUserAuthenticateDto>.Success(authResult);
    }

    public async Task<Result<ApplicationUserDto>> UpdateRole(string userId, string newRoles)
    {
        Guard.Against.NullOrWhiteSpace(userId, nameof(userId));
        Guard.Against.NullOrWhiteSpace(newRoles, nameof(newRoles));
    
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Result<ApplicationUserDto>.Failure(Error.NotFound(AuthConstants.ErrorMessages.UserNotFound));
    
        var roles = newRoles.Split(',').Select(r => r.Trim()).ToList();
        var currentRoles = await _userManager.GetRolesAsync(user);
    
        var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            var errors = removeResult.Errors.Select(e => Error.Validation(e.Description)).ToList();
            return Result<ApplicationUserDto>.Failure(errors);
        }
    
        var addResult = await _userManager.AddToRolesAsync(user, roles);
        if (!addResult.Succeeded)
        {
            var errors = addResult.Errors.Select(e => Error.Validation(e.Description)).ToList();
            return Result<ApplicationUserDto>.Failure(errors);
        }
    
        var updatedRoles = await _userManager.GetRolesAsync(user);
        var applicationUserDto = user.ToApplicationUserDto(updatedRoles);
    
        return Result<ApplicationUserDto>.Success(applicationUserDto);
    }

    public async Task<Result> LogoutAsync(Guid userId)
    {
        Guard.Against.Default(userId, nameof(userId));

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return Result.Failure();

        await RevokeUserRefreshTokenAsync(user);

        return Result.Success();
    }

    public async Task<Result> RevokeTokenAsync(string token)
    {
        Guard.Against.NullOrWhiteSpace(token, nameof(token));

        var users = await _userManager.Users.Where(u => u.RefreshToken == token).ToListAsync();
        foreach (var user in users)
        {
            await RevokeUserRefreshTokenAsync(user);
        }

        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        Guard.Against.Default(userId, nameof(userId));
        Guard.Against.NullOrWhiteSpace(currentPassword, nameof(currentPassword));
        Guard.Against.NullOrWhiteSpace(newPassword, nameof(newPassword));

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return Result.Failure();

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        
        if (result.Succeeded)
        {
            return Result.Success();
        }

        return Result.Failure(result.Errors.Select(e => Error.Validation(e.Description)).ToList());
    }

    public async Task<Result> ResetPasswordAsync(string email)
    {
        Guard.Against.NullOrWhiteSpace(email, nameof(email));

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return Result.Failure(Error.NotFound(AuthConstants.ErrorMessages.UserNotFound));

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        // TODO: Send email with reset token
        // This is where you would integrate with your email service

        return Result.Success();
    }

    public async Task<Result> ConfirmEmailAsync(string userId, string token)
    {
        Guard.Against.NullOrWhiteSpace(userId, nameof(userId));
        Guard.Against.NullOrWhiteSpace(token, nameof(token));

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return Result.Failure(Error.NotFound(AuthConstants.ErrorMessages.UserNotFound));

        var result = await _userManager.ConfirmEmailAsync(user, token);
        
        if (result.Succeeded)
        {
            return Result.Success();
        }
        
        return Result.Failure(result.Errors.Select(e => Error.Validation(e.Description)).ToList());
    }

    public async Task<Result<ApplicationUserDto>> ValidateTokenAsync(string token)
    {
        Guard.Against.NullOrWhiteSpace(token, nameof(token));

        if (!_jwtService.ValidateToken(token))
        {
            return Result<ApplicationUserDto>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidToken));
        }

        var principal = _jwtService.GetPrincipalFromExpiredToken(token);
        var userId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Result<ApplicationUserDto>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidToken));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !user.IsActive)
        {
            return Result<ApplicationUserDto>.Failure(Error.NotFound(AuthConstants.ErrorMessages.UserNotFound));
        }

        var roles = await _userManager.GetRolesAsync(user);

        var applicationUserDto = user.ToApplicationUserDto(roles);

        return Result<ApplicationUserDto>.Success(applicationUserDto);
    }

    private async Task<Result<ApplicationUserAuthenticateDto>> ValidateUserCredentialsAsync(ApplicationUser user, string password)
    {
        var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            var errors = new List<Error>();

            if (result.IsLockedOut)
                errors.Add(Error.Forbidden(AuthConstants.ErrorMessages.AccountLocked));
            else if (result.IsNotAllowed)
                errors.Add(Error.Forbidden(AuthConstants.ErrorMessages.AccountNotAllowed));
            else
                errors.Add(Error.Validation(AuthConstants.ErrorMessages.InvalidCredentials));

            return Result<ApplicationUserAuthenticateDto>.Failure(errors);
        }

        return Result<ApplicationUserAuthenticateDto>.Success(null!);
    }

    private async Task<Result<ApplicationUserAuthenticateDto>> ValidateUserRegistrationAsync(RegisterCommand command)
    {
        var existingUserByEmail = await _userManager.FindByEmailAsync(command.Email);
        if (existingUserByEmail != null)
        {
            return Result<ApplicationUserAuthenticateDto>.Failure(Error.Conflict(AuthConstants.ErrorMessages.EmailRegistered));
        }

        var existingUserByUsername = await _userManager.FindByNameAsync(command.UserName);
        if (existingUserByUsername != null)
        {
            return Result<ApplicationUserAuthenticateDto>.Failure(Error.Conflict(AuthConstants.ErrorMessages.UsernameTaken));
        }

        return Result<ApplicationUserAuthenticateDto>.Success(null!);
    }

    private async Task<IdentityResult> CreateUserWithPasswordAsync(ApplicationUser user, string password)
    {
        return await _userManager.CreateAsync(user, password);
    }

    private async Task AssignDefaultRoleAsync(ApplicationUser user)
    {
        await _userManager.AddToRoleAsync(user, AuthConstants.DefaultRole);
    }

    private async Task<ApplicationUserAuthenticateDto> GenerateAuthenticationTokensAsync(ApplicationUser user)
    {
        Guard.Against.Null(user, nameof(user));

        var roles = await _userManager.GetRolesAsync(user);
        var rolesList = roles.ToList();

        var token = _jwtService.GenerateAccessToken(user, rolesList);
        var refreshToken = _jwtService.GenerateRefreshToken();
        var expiresAt = _jwtService.GetTokenExpiration(token);

        return new ApplicationUserAuthenticateDto
        {
            Token = new TokenDto
            {
                AccessToken = token,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt
            },
            User = user.ToApplicationUserDto(rolesList),
        };
    }

    private async Task UpdateUserRefreshTokenAsync(ApplicationUser user, string refreshToken)
    {
        Guard.Against.Null(user, nameof(user));
        Guard.Against.NullOrWhiteSpace(refreshToken, nameof(refreshToken));

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwtConfig.RefreshTokenExpirationInDays);
        await _userManager.UpdateAsync(user);
    }

    private async Task RevokeUserRefreshTokenAsync(ApplicationUser user)
    {
        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await _userManager.UpdateAsync(user);
    }

    private async Task<Result<ApplicationUser>> ValidateRefreshTokenRequestAsync(RefreshTokenCommand command)
    {
        var principal = _jwtService.GetPrincipalFromExpiredToken(command.Token);
        if (principal == null)
        {
            return Result<ApplicationUser>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidToken));
        }

        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Result<ApplicationUser>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidToken));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null ||
            user.RefreshToken != command.RefreshToken ||
            user.RefreshTokenExpiryTime <= DateTime.UtcNow)
        {
            return Result<ApplicationUser>.Failure(Error.Validation(AuthConstants.ErrorMessages.InvalidRefreshToken));
        }

        return Result<ApplicationUser>.Success(user);
    }
}