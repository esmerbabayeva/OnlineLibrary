using FluentValidation;
using Liber.Application.Common;

namespace Liber.Application.Categories;

public sealed record CategoryRef(string Slug, string NameAz, string NameEn);

public sealed record CategoryDto(
    Guid Id, string Slug, string NameAz, string NameEn, string Icon, int SortOrder, int BookCount, byte[] RowVersion);

public sealed record SaveCategoryRequest(string NameAz, string NameEn, string Icon, int SortOrder, byte[]? RowVersion = null);

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.NameAz).RequiredText(60);
        RuleFor(x => x.NameEn).RequiredText(60);
        RuleFor(x => x.Icon).Matches("^[a-z][a-z-]{0,39}$").WithErrorCode("validation.required").NotNull().WithErrorCode("validation.required");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 999).WithErrorCode("validation.out_of_range");
    }
}
