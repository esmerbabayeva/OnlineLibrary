using FluentValidation;
using Liber.Application.Authors;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Domain.Catalog;

namespace Liber.Application.Books;

public sealed record BookListItem(
    Guid Id, string Slug, string Title, IReadOnlyList<AuthorRef> Authors, string CoverKey, CategoryRef Category,
    string LanguageCode, short? PublishedYear, decimal RatingAverage, int RatingCount, int DownloadCount);

public sealed record BookDetails(
    Guid Id, string Slug, string Title, string Description, IReadOnlyList<AuthorRef> Authors, string CoverKey,
    CategoryRef Category, string LanguageCode, short? PublishedYear, int PageCount, long PdfSizeBytes,
    decimal RatingAverage, int RatingCount, int DownloadCount, string UploadedBy, DateTime ApprovedUtc);

public sealed record BookFilters(IReadOnlyList<string> Languages, short? MinYear, short? MaxYear);

public enum BookSort
{
    Newest,
    Rating,
    Downloads,
    Title
}

public sealed record BookListQuery(
    string? Search = null, string? Category = null, string? Author = null, string? Language = null,
    int? YearFrom = null, int? YearTo = null, BookSort Sort = BookSort.Newest, int Page = 1, int PageSize = 24) : IPagedQuery;

public sealed record ManagedBookListItem(
    Guid Id, string Slug, string Title, IReadOnlyList<AuthorRef> Authors, string CoverKey, CategoryRef Category,
    BookStatus Status, bool IsHidden, string UploadedBy, DateTime CreatedUtc);

public sealed record BookAuthorItem(Guid Id, string Name, bool IsApproved);

public sealed record ModerationEntry(ModerationAction Action, string Actor, string? Reason, DateTime CreatedUtc);

public sealed record ManagedBook(
    Guid Id, string Slug, string Title, string Description, IReadOnlyList<BookAuthorItem> Authors, string CoverKey, Guid CategoryId,
    CategoryRef Category, string LanguageCode, short? PublishedYear, int PageCount, long PdfSizeBytes, BookStatus Status, bool IsHidden,
    string? HiddenReason, string UploadedBy, DateTime RightsConfirmedUtc, DateTime CreatedUtc, IReadOnlyList<ModerationEntry> History, byte[] RowVersion);

public enum ManagedBookSort
{
    Newest,
    Oldest
}

public sealed record ManagedBookListQuery(
    string? Search = null, string? Category = null, BookStatus? Status = null, bool? IsHidden = null, ManagedBookSort Sort = ManagedBookSort.Newest,
    int Page = 1, int PageSize = 20) : IPagedQuery;

/// <summary>What every form that describes a book must contain.</summary>
public interface IBookFields
{
    string Title { get; }
    string Description { get; }
    Guid CategoryId { get; }
    string LanguageCode { get; }
    int? PublishedYear { get; }
}

public sealed record UpdateBookRequest(
    string Title, string Description, Guid CategoryId, string LanguageCode, int? PublishedYear, IReadOnlyList<Guid> AuthorIds,
    byte[] RowVersion) : IBookFields;

public sealed record ApproveBookRequest(byte[] RowVersion);

public sealed record RejectBookRequest(string Reason, byte[] RowVersion);

public sealed record HideBookRequest(string Reason);

internal static class BookFields
{
    public const int MaxAuthors = 10;

    public static BookInfo ToInfo(this IBookFields form, IReadOnlyList<Guid> authorIds) => new(
        form.Title.Trim(), form.Description.Trim(), form.CategoryId, form.LanguageCode, form.PublishedYear, authorIds);

    public static void AddBookFields<T>(this AbstractValidator<T> validator, TimeProvider clock) where T : IBookFields
    {
        validator.RuleFor(x => x.Title).RequiredText(250);
        validator.RuleFor(x => x.Description).RequiredText(4000);
        validator.RuleFor(x => x.CategoryId).NotEmpty().WithErrorCode("validation.required");
        validator.RuleFor(x => x.LanguageCode).Must(code => BookLanguages.All.Contains(code)).WithErrorCode("validation.language");
        validator.RuleFor(x => x.PublishedYear).InclusiveBetween(1, clock.GetUtcNow().Year).WithErrorCode("validation.year");
    }
}

public sealed class BookListQueryValidator : AbstractValidator<BookListQuery>
{
    public BookListQueryValidator()
    {
        this.AddPaging();
        RuleFor(x => x.YearTo).GreaterThanOrEqualTo(x => x.YearFrom)
            .When(x => x.YearFrom is not null && x.YearTo is not null).WithErrorCode("validation.out_of_range");
    }
}

public sealed class ManagedBookListQueryValidator : AbstractValidator<ManagedBookListQuery>
{
    public ManagedBookListQueryValidator() => this.AddPaging();
}

public sealed class UpdateBookRequestValidator : AbstractValidator<UpdateBookRequest>
{
    public UpdateBookRequestValidator(TimeProvider clock)
    {
        this.AddBookFields(clock);
        RuleFor(x => x.AuthorIds).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("validation.author_required")
            .Must(ids => ids.Count <= BookFields.MaxAuthors).WithErrorCode("validation.too_many_authors")
            .Must(ids => ids.Distinct().Count() == ids.Count).WithErrorCode("book.authors_invalid");
    }
}

public sealed class RejectBookRequestValidator : AbstractValidator<RejectBookRequest>
{
    public RejectBookRequestValidator() => RuleFor(x => x.Reason).RequiredText(1000);
}

public sealed class HideBookRequestValidator : AbstractValidator<HideBookRequest>
{
    public HideBookRequestValidator() => RuleFor(x => x.Reason).RequiredText(500);
}
