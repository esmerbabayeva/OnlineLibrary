namespace Liber.Domain.Community;

/// <summary>A category the reader chose to be recommended books from.</summary>
public sealed class UserInterest
{
    public Guid UserId { get; init; }
    public Guid CategoryId { get; init; }
}
