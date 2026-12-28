using FluentValidation;
using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;

namespace Liber.Application.Uploads;

public sealed record UploadListItem(
    Guid Id, string Slug, string Title, IReadOnlyList<BookAuthorItem> Authors, string CoverKey, CategoryRef Category,
    BookStatus Status, string? RejectionReason, bool IsHidden, string? HiddenReason, DateTime CreatedUtc);

public sealed record UploadDetails(
    Guid Id, string Title, string Description, IReadOnlyList<BookAuthorItem> Authors, string CoverKey, Guid CategoryId,
    string LanguageCode, short? PublishedYear, int PageCount, long PdfSizeBytes, BookStatus Status, string? RejectionReason,
    byte[] RowVersion);

public sealed record UploadListQuery(
    string? Search = null, BookStatus? Status = null, int Page = 1, int PageSize = 20) : IPagedQuery;

/// <summary>RowVersion is needed only when an existing upload is corrected.</summary>
public sealed record UploadBookRequest(
    string Title, string Description, Guid CategoryId, string LanguageCode, int? PublishedYear,
    IReadOnlyList<UploadAuthor> Authors, bool RightsConfirmed, byte[]? RowVersion = null) : IBookFields;

public sealed class UploadListQueryValidator : AbstractValidator<UploadListQuery>
{
    public UploadListQueryValidator() => this.AddPaging();
}

public sealed class UploadBookRequestValidator : AbstractValidator<UploadBookRequest>
{
    public UploadBookRequestValidator(TimeProvider clock)
    {
        this.AddBookFields(clock);
        RuleFor(x => x.RightsConfirmed).Equal(true).WithErrorCode("validation.rights_required");
        RuleFor(x => x.Authors).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode("validation.author_required")
            .Must(authors => authors.Count <= BookFields.MaxAuthors).WithErrorCode("validation.too_many_authors")
            .Must(authors => authors.All(IsComplete)).WithErrorCode("validation.author_name");
    }

    private static bool IsComplete(UploadAuthor author) =>
        author.Id is not null || (author.Name is { } name && name.Trim().Length <= 150 && SearchText.Fold(name).Length >= 2);
}
