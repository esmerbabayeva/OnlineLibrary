using FluentValidation;
using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Collections;

/// <summary>CoverKeys holds the first few books, enough to draw the collection.</summary>
public sealed record CollectionListItem(
    Guid Id, string Slug, string Title, string? Description, string Owner, bool IsPublic, int BookCount, IReadOnlyList<string> CoverKeys);

public sealed record CollectionDetails(
    Guid Id, string Slug, string Title, string? Description, string Owner, bool IsPublic, bool IsMine, DateTime UpdatedUtc,
    IReadOnlyList<BookListItem> Books);

/// <summary>One of the reader's collections, seen from the page of a book.</summary>
public sealed record CollectionChoice(Guid Id, string Slug, string Title, bool IsPublic, bool HasBook);

public sealed record CollectionListQuery(string? Search = null, int Page = 1, int PageSize = 12) : IPagedQuery;

public interface ICollectionFields
{
    string Title { get; }
    string? Description { get; }
}

public sealed record CreateCollectionRequest(string Title, string? Description = null, bool IsPublic = false, Guid? BookId = null)
    : ICollectionFields;

public sealed record UpdateCollectionRequest(string Title, string? Description, bool IsPublic) : ICollectionFields;

public sealed record ArrangeCollectionRequest(IReadOnlyList<Guid> BookIds);

internal static class CollectionFields
{
    public static void AddCollectionFields<T>(this AbstractValidator<T> validator) where T : ICollectionFields
    {
        validator.RuleFor(x => x.Title).RequiredText(100);
        validator.RuleFor(x => x.Description).OptionalText(1000);
    }
}

public sealed class CollectionListQueryValidator : AbstractValidator<CollectionListQuery>
{
    public CollectionListQueryValidator() => this.AddPaging();
}

public sealed class CreateCollectionRequestValidator : AbstractValidator<CreateCollectionRequest>
{
    public CreateCollectionRequestValidator() => this.AddCollectionFields();
}

public sealed class UpdateCollectionRequestValidator : AbstractValidator<UpdateCollectionRequest>
{
    public UpdateCollectionRequestValidator() => this.AddCollectionFields();
}

public sealed class ArrangeCollectionRequestValidator : AbstractValidator<ArrangeCollectionRequest>
{
    public ArrangeCollectionRequestValidator() =>
        RuleFor(x => x.BookIds).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode("validation.required")
            .Must(ids => ids.Count <= Collection.MaxBooks).WithErrorCode("validation.out_of_range");
}
