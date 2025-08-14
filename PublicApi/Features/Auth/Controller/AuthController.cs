using System.Security.Claims;
using Application.Common;
using Application.Dtos.ApplicationUser;
using Application.Interfaces;
using DemoAuthService.Features.Auth.Mappers;
using DemoAuthService.Features.Auth.Request;
using DemoAuthService.Features.Auth.Responses;
using DemoAuthService.Features.Common.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace DemoAuthService.Features.Auth.Controller;

[Tags("Auth")]
public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;
    private readonly IDistributedCache _cache;

    public AuthController(IAuthService authService, IDistributedCache cache)
    {
        _authService = authService;
        _cache = cache;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.ToLoginCommand());

        if (result.IsFailure)
            return HandleResult(result);

        var response = result.To<AuthResponse>(rs => rs.ToAuthResponse());

        return HandleResult(response);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _authService.RegisterAsync(request.ToRegisterCommand());

        if (result.IsFailure)
            return HandleResult(result);

        var response = result.To<AuthResponse>(rs => rs.ToAuthResponse());

        return HandleResult(response);
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var result = await _authService.RefreshTokenAsync(request.ToRefreshTokenCommand());

        if (result.IsFailure)
            return HandleResult(result);

        var response = result.To<TokenResponse>(rs => rs.ToTokenResponse());
        return HandleResult(response);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;

        if (!Guid.TryParse(userIdClaim, out var userId))
            return HandleResult(Result.Failure(Error.Validation("Invalid user ID format.")));

        var result = await _authService.LogoutAsync(userId);

        return HandleResult(result);
    }
    
    [HttpPut("role")]
    [Authorize]
    public async Task<IActionResult> UpdateRole([FromQuery] string newRoles)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            return HandleResult(Result.Failure(Error.Validation("Invalid user ID format.")));
        }

        var result = await _authService.UpdateRole(userId, newRoles);

        if (result.IsSuccess)
        {
            var cachekey = $"updateRole_user_{parsedUserId}";
            var updatedTime = DateTime.UtcNow.ToString("o");
            var cacheValue = new { UserId = parsedUserId, UpdatedTime = updatedTime };
            await _cache.SetStringAsync(cachekey, System.Text.Json.JsonSerializer.Serialize(cacheValue), 
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7)
                });
        }

        return HandleResult(result);

    }

    [HttpPost("revoke-token")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RevokeToken([FromBody] string token)
    {
        var result = await _authService.RevokeTokenAsync(token);

        return HandleResult(result);
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        var firstName = User.FindFirst("firstName")?.Value;
        var lastName = User.FindFirst("lastName")?.Value;
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            return HandleResult(Result.Failure(Error.Validation("Invalid user ID format.")));
        }

        var applicationUser = new ApplicationUserDto
        {
            Id = parsedUserId,
            Email = email,
            FirstName = firstName!,
            LastName = lastName!,
            Roles = roles
        };

        var response = new ApplicationUserResponse
        {
            User = applicationUser
        };

        return HandleResult(Result<ApplicationUserResponse>.Success(response));
    }
}