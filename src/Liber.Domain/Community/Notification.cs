using Liber.Domain.Catalog;

namespace Liber.Domain.Community;

public enum NotificationType : byte
{
    BookApproved = 1,
    BookRejected = 2,
    NewBook = 3,
    RequestFulfilled = 4,
    RequestDeclined = 5
}

/// <summary>Holds only the facts. The sentence is written in the language of whoever reads it.</summary>
public sealed class Notification
{
    private Notification() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }

    /// <summary>The title of the book, or the title the reader asked for.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>The published book it leads to.</summary>
    public string? BookSlug { get; private set; }

    /// <summary>The rejected book, which has no public page.</summary>
    public Guid? BookId { get; private set; }
    public string? AuthorName { get; private set; }

    /// <summary>Why the book or the request was turned down.</summary>
    public string? Reason { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public DateTime? ReadUtc { get; private set; }

    public static Notification BookApproved(Book book, DateTime utcNow) => new()
    {
        UserId = book.UploadedById, Type = NotificationType.BookApproved, Title = book.Title, BookSlug = book.Slug, CreatedUtc = utcNow
    };

    public static Notification BookRejected(Book book, DateTime utcNow) => new()
    {
        UserId = book.UploadedById, Type = NotificationType.BookRejected, Title = book.Title, BookId = book.Id,
        Reason = book.RejectionReason, CreatedUtc = utcNow
    };

    public static Notification NewBook(Guid followerId, Book book, string authorName, DateTime utcNow) => new()
    {
        UserId = followerId, Type = NotificationType.NewBook, Title = book.Title, BookSlug = book.Slug, AuthorName = authorName, CreatedUtc = utcNow
    };

    public static Notification RequestAnswered(BookRequest request, string? bookSlug, DateTime utcNow) => new()
    {
        UserId = request.RequesterId,
        Type = request.Status switch
        {
            BookRequestStatus.Fulfilled => NotificationType.RequestFulfilled,
            BookRequestStatus.Declined => NotificationType.RequestDeclined,
            _ => throw new InvalidOperationException("The request has no answer yet.")
        },
        Title = request.Title, BookSlug = bookSlug, Reason = request.Reason, CreatedUtc = utcNow
    };
}
