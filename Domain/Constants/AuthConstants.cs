namespace Domain.Constants;

public abstract class AuthConstants
{
    public const string DefaultRole = "User";

    public static class ErrorMessages
    {
        public const string InvalidCredentials = "Invalid email or password.";
        public const string AccountLocked = "Account is locked out.";
        public const string AccountNotAllowed = "Account is not allowed to sign in.";
        public const string EmailRegistered = "Email is already registered.";
        public const string UsernameTaken = "Username is already taken.";
        public const string InvalidToken = "Invalid token.";
        public const string InvalidRefreshToken = "Invalid refresh token.";
        public const string UserNotFound = "User not found or inactive.";
    }
}