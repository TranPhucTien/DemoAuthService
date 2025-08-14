using Application.Dtos.ApplicationUser;
using Application.Dtos.Auth;

namespace DemoAuthService.Features.Auth.Responses;

public record class AuthResponse
{
    public ApplicationUserDto User { get; set; } = new();
    public TokenDto Token { get; set; } = new();
}