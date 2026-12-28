namespace Liber.Application.Common;

public static class Errors
{
    public static class Auth
    {
        public static readonly Error EmailTaken = new("auth.email_taken", ErrorType.Conflict);
        public static readonly Error InvalidCredentials = new("auth.invalid_credentials", ErrorType.Unauthorized);
        public static readonly Error LockedOut = new("auth.locked_out", ErrorType.Forbidden);
        public static readonly Error Blocked = new("auth.account_blocked", ErrorType.Forbidden);
        public static readonly Error SessionExpired = new("auth.session_expired", ErrorType.Unauthorized);
        public static readonly Error ResetTokenInvalid = new("auth.reset_token_invalid", ErrorType.Validation);
        public static readonly Error WrongCurrentPassword = new("auth.wrong_current_password", ErrorType.Validation);
    }

    public static class Users
    {
        public static readonly Error NotFound = new("user.not_found", ErrorType.NotFound);
        public static readonly Error CannotModifySelf = new("user.cannot_modify_self", ErrorType.Conflict);
    }

    public static class Files
    {
        public static readonly Error ImageInvalid = new("file.image_invalid", ErrorType.Validation);
        public static readonly Error ImageTooLarge = new("file.image_too_large", ErrorType.Validation);
        public static readonly Error NotFound = new("file.not_found", ErrorType.NotFound);
    }
}
