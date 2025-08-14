using Application.Dtos.Auth;

namespace Application.Dtos.ApplicationUser;

public record class ApplicationUserAuthenticateDto
{
    public ApplicationUserDto User { get; set; } = new();
    public TokenDto Token { get; set; } = new();
}