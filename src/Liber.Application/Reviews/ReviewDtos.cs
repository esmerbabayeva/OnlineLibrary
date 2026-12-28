using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Reviews;

public sealed record Reviewer(string FullName, string? AvatarKey);

public sealed record ReviewItem(Guid Id, Reviewer User, int Rating, string Text, DateTime CreatedUtc);

public sealed record OwnReview(Guid Id, int Rating, string? Text, bool IsHidden);

public sealed record ReviewListQuery(int Page = 1, int PageSize = 10) : IPagedQuery
{
    string? IPagedQuery.Search => null;
}

public sealed record SaveReviewRequest(int Rating, string? Text);

public sealed record ReviewedBookRef(string Slug, string Title, string CoverKey);

public sealed record ManagedReviewListItem(
    Guid Id, Reviewer User, ReviewedBookRef Book, int Rating, string? Text, bool IsHidden, DateTime CreatedUtc);

public sealed record ManagedReviewListQuery(
    string? Search = null, int? Rating = null, bool? IsHidden = null, int Page = 1, int PageSize = 20) : IPagedQuery;

public sealed record SetHiddenRequest(bool IsHidden);

public sealed class ReviewListQueryValidator : AbstractValidator<ReviewListQuery>
{
    public ReviewListQueryValidator() => this.AddPaging();
}

public sealed class ManagedReviewListQueryValidator : AbstractValidator<ManagedReviewListQuery>
{
    public ManagedReviewListQueryValidator()
    {
        this.AddPaging();
        RuleFor(x => x.Rating).InclusiveBetween(Review.MinRating, Review.MaxRating).WithErrorCode("validation.out_of_range");
    }
}

public sealed class SaveReviewRequestValidator : AbstractValidator<SaveReviewRequest>
{
    public SaveReviewRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(Review.MinRating, Review.MaxRating).WithErrorCode("validation.rating_required");
        RuleFor(x => x.Text).OptionalText(2000);
    }
}
