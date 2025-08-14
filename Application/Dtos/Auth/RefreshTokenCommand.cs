using System.ComponentModel.DataAnnotations;

namespace Application.Dtos.Auth;

public record class RefreshTokenCommand
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}