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
    BookStatus Status, bool IsHidden, DateTime CreatedUtc);

public sealed record ManagedBook(
    Guid Id, string Slug, string Title, string Description, IReadOnlyList<AuthorRef> Authors, string CoverKey, Guid CategoryId,
    string LanguageCode, short? PublishedYear, int PageCount, long PdfSizeBytes, BookStatus Status, bool IsHidden, byte[] RowVersion);

public sealed record ManagedBookListQuery(
    string? Search = null, string? Category = null, BookStatus? Status = null, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed record UpdateBookRequest(
    string Title, string Description, Guid CategoryId, string LanguageCode, int? PublishedYear, IReadOnlyList<Guid> AuthorIds,
    byte[] RowVersion)
{
    internal BookInfo ToInfo() =>
        new(Title.Trim(), Description.Trim(), CategoryId, LanguageCode, PublishedYear, AuthorIds);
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
        RuleFor(x => x.Title).RequiredText(250);
        RuleFor(x => x.Description).RequiredText(4000);
        RuleFor(x => x.CategoryId).NotEmpty().WithErrorCode("validation.required");
        RuleFor(x => x.LanguageCode).Must(code => BookLanguages.All.Contains(code)).WithErrorCode("validation.language");
        RuleFor(x => x.PublishedYear).InclusiveBetween(1, clock.GetUtcNow().Year).WithErrorCode("validation.year");
        RuleFor(x => x.AuthorIds).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("validation.author_required")
            .Must(ids => ids.Count <= 10).WithErrorCode("validation.too_many_authors")
            .Must(ids => ids.Distinct().Count() == ids.Count).WithErrorCode("book.authors_invalid");
    }
}
