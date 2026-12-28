using FluentValidation;
using Liber.Application.Common;

namespace Liber.Application.Profile;

public sealed record UpdateProfileRequest(string FullName);

public sealed record UpdateLanguageRequest(string Language);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator() => RuleFor(x => x.FullName).PersonName();
}

public sealed class UpdateLanguageRequestValidator : AbstractValidator<UpdateLanguageRequest>
{
    public UpdateLanguageRequestValidator() => RuleFor(x => x.Language).SupportedLanguage();
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithErrorCode("validation.required");
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}
