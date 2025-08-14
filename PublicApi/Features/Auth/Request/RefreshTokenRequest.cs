namespace DemoAuthService.Features.Auth.Request;

public record RefreshTokenRequest
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}