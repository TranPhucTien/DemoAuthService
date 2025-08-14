using System.Security.Claims;
using Application.Interfaces;
using Domain.Constants;
using Microsoft.AspNetCore.Http;

namespace Infrastructure;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private ClaimsPrincipal? UserClaims => _httpContextAccessor.HttpContext?.User;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            var userIdValue = GetClaimValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(userIdValue, out var userId) ? userId : null;
        }
    }

    public string? UserName => GetClaimValue(ClaimTypes.Name);

    public string? Email => GetClaimValue(ClaimTypes.Email);

    public bool IsAuthenticated => UserClaims?.Identity?.IsAuthenticated ?? false;

    public IEnumerable<string> Roles => UserClaims?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? Enumerable.Empty<string>();

    public bool IsInRole(string role) => UserClaims?.IsInRole(role) ?? false;

    public bool HasPermission(string permission) => UserClaims?.HasClaim(ClaimConstants.Permission, permission) ?? false;

    private string? GetClaimValue(string claimType) => UserClaims?.FindFirst(claimType)?.Value;
}