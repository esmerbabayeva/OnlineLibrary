using Liber.Domain.Common;
using Liber.Domain.Users;

namespace Liber.Domain.Community;

public enum BookRequestStatus : byte
{
    Open = 1,
    Fulfilled = 2,
    Declined = 3
}

/// <summary>A reader asks for a book that is not in the library.</summary>
public sealed class BookRequest : BaseEntity
{
    public const int MaxOpenPerReader = 20;

    private BookRequest() { }

    public BookRequest(Guid requesterId, string title, string? authorName, string? note)
    {
        RequesterId = requesterId;
        Title = title;
        AuthorName = authorName;
        Note = note;
        SearchKey = CreateSearchKey(title, authorName);
    }

    public Guid RequesterId { get; private set; }
    public AppUser Requester { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public string? AuthorName { get; private set; }
    public string? Note { get; private set; }

    /// <summary>Title and author in the simplified form used for search and for finding repeats.</summary>
    public string SearchKey { get; private set; } = string.Empty;

    public BookRequestStatus Status { get; private set; } = BookRequestStatus.Open;

    /// <summary>The book that answered the request.</summary>
    public Guid? BookId { get; private set; }
    public string? Reason { get; private set; }
    public Guid? AnsweredById { get; private set; }
    public AppUser? AnsweredBy { get; private set; }
    public DateTime? AnsweredUtc { get; private set; }

    public static string CreateSearchKey(string title, string? authorName) => SearchText.Fold($"{title} {authorName}".Trim());

    public void Fulfill(Guid bookId, Guid actorId, DateTime utcNow)
    {
        Answer(BookRequestStatus.Fulfilled, actorId, utcNow);
        BookId = bookId;
    }

    public void Decline(string reason, Guid actorId, DateTime utcNow)
    {
        Answer(BookRequestStatus.Declined, actorId, utcNow);
        Reason = reason;
    }

    private void Answer(BookRequestStatus status, Guid actorId, DateTime utcNow)
    {
        if (Status is not BookRequestStatus.Open) throw new InvalidOperationException($"The request is already {Status}.");
        Status = status;
        AnsweredById = actorId;
        AnsweredUtc = utcNow;
    }
}
