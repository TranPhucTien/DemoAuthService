using Ardalis.GuardClauses;

namespace Infrastructure.Extensions;

public static class GuardExtensions
{
    public static string SecretKeyLength(this IGuardClause guardClause, string secretKey, string parameterName, int minLength = 32)
    {
        Guard.Against.NullOrWhiteSpace(secretKey, parameterName);

        if (secretKey.Length < minLength)
        {
            throw new ArgumentException($"Secret key must be at least {minLength} characters long for security", parameterName);
        }

        return secretKey;
    }
}