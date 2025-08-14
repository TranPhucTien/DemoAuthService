using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.Interfaces;
using Ardalis.GuardClauses;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Configurations;
using Infrastructure.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure;

public class JwtService : IJwtService
{
    private readonly JwtConfiguration _jwtConfig;
    private readonly SymmetricSecurityKey _securityKey;
    private readonly TokenValidationParameters _tokenValidationParameters;

    public JwtService(IOptions<JwtConfiguration> options)
    {
        Guard.Against.Null(options, nameof(options));
        _jwtConfig = Guard.Against.Null(options.Value, nameof(options.Value));

        ValidateConfiguration(_jwtConfig);

        _securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtConfig.SecretKey));
        _tokenValidationParameters = CreateTokenValidationParameters();
    }

    public string GenerateAccessToken(ApplicationUser user, IEnumerable<string> roles)
    {
        Guard.Against.Null(user, nameof(user));
        Guard.Against.Null(roles, nameof(roles));

        var rolesList = roles.ToList();
        Guard.Against.NullOrEmpty(rolesList, nameof(roles));

        var tokenHandler = new JwtSecurityTokenHandler();
        var claims = CreateClaims(user, rolesList);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtConfig.ExpirationInMinutes),
            Issuer = _jwtConfig.Issuer,
            Audience = _jwtConfig.Audience,
            SigningCredentials = new SigningCredentials(_securityKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        const int tokenSize = 64;
        var randomBytes = new byte[tokenSize];

        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);

        return Convert.ToBase64String(randomBytes);
    }

    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        Guard.Against.NullOrWhiteSpace(token, nameof(token));

        var tokenHandler = new JwtSecurityTokenHandler();

        var validationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _securityKey,
            ValidateLifetime = false,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken securityToken);

            ValidateJwtSecurityToken(securityToken);

            return principal;
        }
        catch (SecurityTokenException)
        {
            throw new InvalidJwtTokenException();
        }
    }

    public bool ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            tokenHandler.ValidateToken(token, _tokenValidationParameters, out _);
            return true;
        }
        catch (SecurityTokenException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public DateTime GetTokenExpiration(string token)
    {
        Guard.Against.NullOrWhiteSpace(token, nameof(token));

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(token);
            return jwtToken.ValidTo;
        }
        catch (ArgumentException ex)
        {
            throw new InvalidJwtTokenException("Invalid token format", ex);
        }
    }

    private static void ValidateConfiguration(JwtConfiguration config)
    {
        Guard.Against.NullOrWhiteSpace(config.SecretKey, nameof(config.SecretKey));
        Guard.Against.NullOrWhiteSpace(config.Issuer, nameof(config.Issuer));
        Guard.Against.NullOrWhiteSpace(config.Audience, nameof(config.Audience));
        Guard.Against.NegativeOrZero(config.ExpirationInMinutes, nameof(config.ExpirationInMinutes));

        if (config.SecretKey.Length < 32)
        {
            Guard.Against.SecretKeyLength(config.SecretKey, nameof(config.SecretKey));
        }
    }

    private static void ValidateJwtSecurityToken(SecurityToken securityToken)
    {
        if (securityToken is not JwtSecurityToken jwtSecurityToken)
            throw new InvalidJwtTokenException("Token is not a valid JWT");

        if (!jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            throw new InvalidJwtTokenException("Token algorithm is not supported");
    }

    private TokenValidationParameters CreateTokenValidationParameters()
    {
        return new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _securityKey,
            ValidateIssuer = true,
            ValidIssuer = _jwtConfig.Issuer,
            ValidateAudience = true,
            ValidAudience = _jwtConfig.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RequireExpirationTime = true,
            RequireSignedTokens = true
        };
    }

    private static List<Claim> CreateClaims(ApplicationUser user, IReadOnlyList<string> roles)
    {
        Guard.Against.Null(user, nameof(user));
        Guard.Against.Null(roles, nameof(roles));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(TokenConstants.FirstNameClaim, user.FirstName),
            new(TokenConstants.LastNameClaim, user.LastName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return claims;
    }
}