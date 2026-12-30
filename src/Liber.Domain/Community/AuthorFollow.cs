namespace Liber.Domain.Community;

/// <summary>The reader is told when a new book by this author is published.</summary>
public sealed class AuthorFollow
{
    public Guid UserId { get; init; }
    public Guid AuthorId { get; init; }
    public DateTime CreatedUtc { get; init; }
}
