using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Users;

namespace Liber.Domain.Community;

public sealed class Review : BaseEntity
{
    public const int MinRating = 1;
    public const int MaxRating = 5;

    private Review() { }

    public Review(Guid bookId, Guid userId, int rating, string? text)
    {
        BookId = bookId;
        UserId = userId;
        Update(rating, text);
    }

    public Guid BookId { get; private set; }
    public Book Book { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public AppUser User { get; private set; } = null!;
    public byte Rating { get; private set; }
    public string? Text { get; private set; }
    public bool IsHidden { get; set; }

    /// <summary>What this review adds to the book's rating.</summary>
    public int? CountedRating => IsHidden || IsDeleted ? null : Rating;

    public void Update(int rating, string? text)
    {
        if (rating is < MinRating or > MaxRating) throw new ArgumentOutOfRangeException(nameof(rating), rating, null);
        Rating = (byte)rating;
        Text = text;
    }
}

public readonly record struct RatingChange(int Count, int Sum)
{
    public static RatingChange Between(int? before, int? after) =>
        new((after is null ? 0 : 1) - (before is null ? 0 : 1), (after ?? 0) - (before ?? 0));
}
