namespace Liber.Domain.Community;

public sealed class Favorite
{
    public Guid UserId { get; init; }
    public Guid BookId { get; init; }
    public DateTime CreatedUtc { get; init; }
}

/// <summary>One row per reader and book, so repeated downloads do not raise the counter.</summary>
public sealed class BookDownload
{
    public Guid UserId { get; init; }
    public Guid BookId { get; init; }
    public DateTime FirstDownloadedUtc { get; init; }
    public DateTime LastDownloadedUtc { get; init; }
}
