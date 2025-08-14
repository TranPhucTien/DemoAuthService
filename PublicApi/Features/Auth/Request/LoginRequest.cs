using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace DemoAuthService.Features.Auth.Request;

public record class LoginRequest
{
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;
}