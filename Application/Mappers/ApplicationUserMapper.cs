using Application.Dtos.ApplicationUser;
using Application.Dtos.Auth;
using Domain.Entities;

namespace Application.Mappers;

public static class ApplicationUserMapper
{
    public static ApplicationUserDto ToApplicationUserDto(this ApplicationUser user, IEnumerable<string> roles)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user), "User cannot be null");
        }

        return new ApplicationUserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Roles = roles,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
        };
    }

    public static TokenDto TokenDto(this ApplicationUserAuthenticateDto result)
    {
        if (result == null)
        {
            throw new ArgumentNullException(nameof(result), "result cannot be null");
        }

        return new TokenDto
        {
            AccessToken = result.Token.AccessToken,
            RefreshToken = result.Token.RefreshToken,
            ExpiresAt = result.Token.ExpiresAt,
        };
    }
}