using Liber.Domain.Common;

namespace Liber.Domain.Community;

public enum ReadingShelf : byte { WantToRead = 1, Reading, Finished }

/// <summary>Where a reader stopped in a book and which of the reader's lists it is on.</summary>
public sealed class UserBook
{
    public Guid UserId { get; init; }
    public Guid BookId { get; init; }
    public ReadingShelf? Shelf { get; private set; }

    /// <summary>When the book came to its current list; for a finished book, the day it was finished.</summary>
    public DateTime? ShelvedUtc { get; private set; }
    public int? LastPage { get; private set; }
    public DateTime? LastReadUtc { get; private set; }

    public void MoveTo(ReadingShelf? shelf, DateTime utcNow)
    {
        if (shelf == Shelf) return;
        Shelf = shelf;
        ShelvedUtc = shelf is null ? null : utcNow;
    }

    /// <summary>Opening a finished book again does not take it off the finished list.</summary>
    public void StopAt(int page, DateTime utcNow)
    {
        LastPage = page;
        LastReadUtc = utcNow;
        if (Shelf is not ReadingShelf.Finished) MoveTo(ReadingShelf.Reading, utcNow);
    }
}

public sealed class Bookmark
{
    public Guid UserId { get; init; }
    public Guid BookId { get; init; }
    public int Page { get; init; }
    public DateTime CreatedUtc { get; init; }
}

/// <summary>A private note, so it is removed for good when the reader deletes it.</summary>
public sealed class BookNote(Guid userId, Guid bookId, int page, string text) : BaseEntity
{
    public const int MaxPerBook = 500;

    public Guid UserId { get; private set; } = userId;
    public Guid BookId { get; private set; } = bookId;
    public int Page { get; private set; } = page;
    public string Text { get; set; } = text;
}

public sealed class ReadingGoal
{
    public const int MaxBooks = 1000;

    public Guid UserId { get; init; }
    public int Year { get; init; }
    public int TargetBooks { get; set; }
}
