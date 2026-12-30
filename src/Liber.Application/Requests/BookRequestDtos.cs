using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Requests;

public sealed record CreateBookRequest(string Title, string? AuthorName, string? Note);

public sealed record FulfillBookRequest(Guid BookId);

public sealed record DeclineBookRequest(string Reason);

public sealed record RequestedBook(string Slug, string Title, string CoverKey);

/// <summary>
/// Book is empty while the request is open, and also when the book was hidden later.
/// Requester and AnsweredBy are filled in only for the staff.
/// </summary>
public sealed record BookRequestItem(
    Guid Id, string Title, string? AuthorName, string? Note, BookRequestStatus Status, DateTime CreatedUtc,
    RequestedBook? Book, string? Reason, DateTime? AnsweredUtc, string? Requester, string? AnsweredBy);

public sealed record BookRequestListQuery(string? Search = null, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed record ManagedBookRequestQuery(string? Search = null, BookRequestStatus? Status = null, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed class CreateBookRequestValidator : AbstractValidator<CreateBookRequest>
{
    public CreateBookRequestValidator()
    {
        RuleFor(x => x.Title).RequiredText(250);
        RuleFor(x => x.AuthorName).OptionalText(150);
        RuleFor(x => x.Note).OptionalText(1000);
    }
}

public sealed class DeclineBookRequestValidator : AbstractValidator<DeclineBookRequest>
{
    public DeclineBookRequestValidator() => RuleFor(x => x.Reason).RequiredText(1000);
}

public sealed class BookRequestListQueryValidator : AbstractValidator<BookRequestListQuery>
{
    public BookRequestListQueryValidator() => this.AddPaging();
}

public sealed class ManagedBookRequestQueryValidator : AbstractValidator<ManagedBookRequestQuery>
{
    public ManagedBookRequestQueryValidator() => this.AddPaging();
}
