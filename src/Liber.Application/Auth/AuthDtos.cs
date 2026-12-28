using FluentValidation;
using Liber.Application.Common;
using Liber.Application.Users;

namespace Liber.Application.Auth;

public sealed record RegisterRequest(string FullName, string Email, string Password, string PreferredLanguage = "az");

public sealed record LoginRequest(string Email, string Password);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(Guid UserId, string Token, string NewPassword);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresUtc, UserDto User);

/// <summary>The refresh token travels only in an HttpOnly cookie and never in the response body.</summary>
public sealed record AuthSession(AuthResponse Response, string RefreshToken, DateTime RefreshTokenExpiresUtc);

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).PersonName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.PreferredLanguage).SupportedLanguage();
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithErrorCode("validation.required");
        RuleFor(x => x.Password).NotEmpty().WithErrorCode("validation.required")
            .MaximumLength(128).WithErrorCode("validation.too_long");
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator() => RuleFor(x => x.Email).ValidEmail();
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithErrorCode("validation.required");
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}
