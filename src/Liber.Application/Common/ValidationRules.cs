using FluentValidation;
using Liber.Domain.Users;

namespace Liber.Application.Common;

public static class ValidationRules
{
    public const int MinPasswordLength = 8;

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithErrorCode("validation.required")
        .MaximumLength(256).WithErrorCode("validation.too_long")
        .EmailAddress().WithErrorCode("validation.email");

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithErrorCode("validation.required")
        .MaximumLength(128).WithErrorCode("validation.too_long")
        .Must(p => p.Length >= MinPasswordLength && p.Any(char.IsLetter) && p.Any(char.IsDigit))
        .WithErrorCode("validation.password_weak");

    public static IRuleBuilderOptions<T, string> PersonName<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Cascade(CascadeMode.Stop)
        .Must(n => !string.IsNullOrWhiteSpace(n)).WithErrorCode("validation.required")
        .Must(n => n.Trim().Length >= 2).WithErrorCode("validation.too_short")
        .MaximumLength(100).WithErrorCode("validation.too_long");

    public static IRuleBuilderOptions<T, string> SupportedLanguage<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Must(Languages.IsSupported).WithErrorCode("validation.language");

    public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilderInitial<T, string> rule, int maxLength) => rule
        .Cascade(CascadeMode.Stop)
        .Must(text => !string.IsNullOrWhiteSpace(text)).WithErrorCode("validation.required")
        .Must(text => text.Trim().Length <= maxLength).WithErrorCode("validation.too_long");

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(this IRuleBuilderInitial<T, string?> rule, int maxLength) => rule
        .Must(text => text is null || text.Trim().Length <= maxLength).WithErrorCode("validation.too_long");

    public static void AddPaging<T>(this AbstractValidator<T> validator) where T : IPagedQuery
    {
        validator.RuleFor(x => x.Page).InclusiveBetween(1, 100_000).WithErrorCode("validation.out_of_range");
        validator.RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithErrorCode("validation.out_of_range");
        validator.RuleFor(x => x.Search).MaximumLength(100).WithErrorCode("validation.too_long");
    }

    public static string? NullIfBlank(this string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
