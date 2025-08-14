using Application.Dtos.ApplicationUser;

namespace DemoAuthService.Features.Auth.Responses;

public class ApplicationUserResponse
{
    public ApplicationUserDto User { get; set; } = new();
}