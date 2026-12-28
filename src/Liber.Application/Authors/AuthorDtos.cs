using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;

namespace Liber.Application.Authors;

public sealed record AuthorRef(Guid Id, string Slug, string Name);

public sealed record AuthorListItem(
    Guid Id, string Slug, string FullName, string? PhotoKey, string? CountryCode, short? BirthYear, short? DeathYear,
    bool IsApproved, int BookCount);

public sealed record AuthorDto(
    Guid Id, string Slug, string FullName, string? BioAz, string? BioEn, string? PhotoKey, string? CountryCode,
    short? BirthYear, byte? BirthMonth, byte? BirthDay, short? DeathYear, byte? DeathMonth, byte? DeathDay,
    int BookCount, byte[] RowVersion);

public enum AuthorSort
{
    Name,
    Books,
    Newest
}

public sealed record AuthorListQuery(
    string? Search = null, AuthorSort Sort = AuthorSort.Name, int Page = 1, int PageSize = 24) : IPagedQuery;

public sealed record SaveAuthorRequest(
    string FullName, string? BioAz, string? BioEn, string? CountryCode,
    int? BirthYear, int? BirthMonth, int? BirthDay, int? DeathYear, int? DeathMonth, int? DeathDay,
    byte[]? RowVersion = null)
{
    internal PartialDate Birth => new(BirthYear, BirthMonth, BirthDay);
    internal PartialDate Death => new(DeathYear, DeathMonth, DeathDay);

    internal AuthorInfo ToInfo() =>
        new(FullName.Trim(), BioAz.NullIfBlank(), BioEn.NullIfBlank(), CountryCode.NullIfBlank(), Birth, Death);
}

public sealed class AuthorListQueryValidator : AbstractValidator<AuthorListQuery>
{
    public AuthorListQueryValidator() => this.AddPaging();
}

public sealed class SaveAuthorRequestValidator : AbstractValidator<SaveAuthorRequest>
{
    public SaveAuthorRequestValidator(TimeProvider clock)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        RuleFor(x => x.FullName).RequiredText(150);
        RuleFor(x => x.BioAz).OptionalText(6000);
        RuleFor(x => x.BioEn).OptionalText(6000);
        RuleFor(x => x.CountryCode).Matches("^[A-Z]{2}$").WithErrorCode("validation.country")
            .When(x => !string.IsNullOrWhiteSpace(x.CountryCode));
        RuleFor(x => x.BirthYear).Must((x, _) => x.Birth.IsValid(today)).WithErrorCode("validation.date");
        RuleFor(x => x.DeathYear).Cascade(CascadeMode.Stop)
            .Must((x, _) => x.Death.IsValid(today)).WithErrorCode("validation.date")
            .Must((x, _) => !x.Birth.IsAfter(x.Death)).WithErrorCode("validation.death_before_birth");
    }
}
