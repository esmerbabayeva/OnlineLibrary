using System.Linq.Expressions;
using Liber.Domain.Common;
using Liber.Domain.Users;

namespace Liber.Domain.Catalog;

public enum BookStatus : byte
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public sealed record BookInfo(
    string Title, string Description, Guid CategoryId, string LanguageCode, int? PublishedYear, IReadOnlyList<Guid> AuthorIds);

public sealed record PdfFile(string Key, long SizeBytes, string Sha256, int PageCount);

public sealed class Book : BaseEntity
{
    /// <summary>Waiting and rejected books together. Without a limit one account could fill the disk.</summary>
    public const int MaxUnpublishedPerReader = 20;

    /// <summary>The only definition of what readers may see.</summary>
    public static readonly Expression<Func<Book, bool>> IsPublic =
        book => book.Status == BookStatus.Approved && !book.IsHidden;

    private readonly List<BookAuthor> _authors = [];
    private readonly List<BookModerationLog> _history = [];

    private Book() { }

    public Book(string slug, BookInfo info, PdfFile pdf, string coverKey, Guid uploadedById, DateTime rightsConfirmedUtc)
    {
        Slug = slug;
        CoverKey = coverKey;
        UploadedById = uploadedById;
        RightsConfirmedUtc = rightsConfirmedUtc;
        Stats = new BookStats();
        Update(info);
        ReplacePdf(pdf);
        Log(ModerationAction.Submitted, uploadedById, rightsConfirmedUtc);
    }

    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string SearchTitle { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public string LanguageCode { get; private set; } = string.Empty;
    public short? PublishedYear { get; private set; }
    public string CoverKey { get; set; } = string.Empty;

    public int PageCount { get; private set; }
    public string PdfKey { get; private set; } = string.Empty;
    public long PdfSizeBytes { get; private set; }
    public string PdfSha256 { get; private set; } = string.Empty;

    public Guid UploadedById { get; private set; }
    public AppUser UploadedBy { get; private set; } = null!;
    public DateTime RightsConfirmedUtc { get; private set; }

    public BookStatus Status { get; private set; } = BookStatus.Pending;
    public string? RejectionReason { get; private set; }
    public DateTime? ApprovedUtc { get; private set; }
    public bool IsHidden { get; private set; }
    public string? HiddenReason { get; private set; }

    public BookStats Stats { get; private set; } = null!;

    public IReadOnlyCollection<BookAuthor> Authors => _authors;
    public IReadOnlyCollection<BookModerationLog> History => _history;

    /// <summary>Once approved, a book changes only through the staff.</summary>
    public bool IsEditableByUploader => Status is not BookStatus.Approved;

    public bool CanBeHidden => Status is BookStatus.Approved && !IsHidden;

    public void Update(BookInfo info)
    {
        Title = info.Title;
        SearchTitle = SearchText.Fold(info.Title);
        Description = info.Description;
        CategoryId = info.CategoryId;
        LanguageCode = info.LanguageCode;
        PublishedYear = (short?)info.PublishedYear;
        SetAuthors(info.AuthorIds);
    }

    public void ReplacePdf(PdfFile pdf)
    {
        PdfKey = pdf.Key;
        PdfSizeBytes = pdf.SizeBytes;
        PdfSha256 = pdf.Sha256;
        PageCount = pdf.PageCount;
    }

    public void Approve(Guid actorId, DateTime utcNow)
    {
        RequirePending();
        Status = BookStatus.Approved;
        ApprovedUtc = utcNow;
        Log(ModerationAction.Approved, actorId, utcNow);
    }

    public void Reject(Guid actorId, string reason, DateTime utcNow)
    {
        RequirePending();
        Status = BookStatus.Rejected;
        RejectionReason = reason;
        Log(ModerationAction.Rejected, actorId, utcNow, reason);
    }

    /// <summary>Saves the uploader's correction. A rejected book returns to the queue, a waiting one keeps its place.</summary>
    public void Resubmit(DateTime utcNow)
    {
        if (!IsEditableByUploader) throw new InvalidOperationException("An approved book cannot be resubmitted.");
        RightsConfirmedUtc = utcNow;
        if (Status is BookStatus.Pending) return;

        Status = BookStatus.Pending;
        RejectionReason = null;
        Log(ModerationAction.Resubmitted, UploadedById, utcNow);
    }

    /// <summary>Takes a published book away from readers, for example while a report is being checked.</summary>
    public void Hide(Guid actorId, string reason, DateTime utcNow)
    {
        if (!CanBeHidden) throw new InvalidOperationException("Only a published book can be hidden.");
        IsHidden = true;
        HiddenReason = reason;
        Log(ModerationAction.Hidden, actorId, utcNow, reason);
    }

    public void Unhide(Guid actorId, DateTime utcNow)
    {
        if (!IsHidden) throw new InvalidOperationException("The book is not hidden.");
        IsHidden = false;
        HiddenReason = null;
        Log(ModerationAction.Unhidden, actorId, utcNow);
    }

    private void RequirePending()
    {
        if (Status is not BookStatus.Pending) throw new InvalidOperationException($"A book cannot be reviewed while it is {Status}.");
    }

    private void Log(ModerationAction action, Guid actorId, DateTime utcNow, string? reason = null) =>
        _history.Add(new BookModerationLog { ActorId = actorId, Action = action, Reason = reason, CreatedUtc = utcNow });

    private void SetAuthors(IReadOnlyList<Guid> authorIds)
    {
        _authors.RemoveAll(link => !authorIds.Contains(link.AuthorId));
        for (var index = 0; index < authorIds.Count; index++)
        {
            var link = _authors.Find(l => l.AuthorId == authorIds[index]);
            if (link is null) _authors.Add(link = new BookAuthor { AuthorId = authorIds[index] });
            link.SortOrder = index;
        }
    }
}

public sealed class BookAuthor
{
    public Guid BookId { get; init; }
    public Book Book { get; init; } = null!;
    public Guid AuthorId { get; init; }
    public Author Author { get; init; } = null!;
    public int SortOrder { get; set; }
}
