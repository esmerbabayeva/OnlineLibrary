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
    /// <summary>The score of a book without ratings: the average that new ratings are weighed against.</summary>
    public const decimal NeutralRatingScore = 3.5m;

    /// <summary>The only definition of what readers may see.</summary>
    public static readonly Expression<Func<Book, bool>> IsPublic =
        book => book.Status == BookStatus.Approved && !book.IsHidden;

    private readonly List<BookAuthor> _authors = [];

    private Book() { }

    public Book(string slug, BookInfo info, PdfFile pdf, string coverKey, Guid uploadedById, DateTime rightsConfirmedUtc)
    {
        Slug = slug;
        PdfKey = pdf.Key;
        PdfSizeBytes = pdf.SizeBytes;
        PdfSha256 = pdf.Sha256;
        PageCount = pdf.PageCount;
        CoverKey = coverKey;
        UploadedById = uploadedById;
        RightsConfirmedUtc = rightsConfirmedUtc;
        Update(info);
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

    public decimal RatingAverage { get; private set; }
    public int RatingCount { get; private set; }
    public decimal RatingScore { get; private set; } = NeutralRatingScore;
    public int DownloadCount { get; private set; }

    public IReadOnlyCollection<BookAuthor> Authors => _authors;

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

    public void Approve(DateTime utcNow)
    {
        Status = BookStatus.Approved;
        RejectionReason = null;
        ApprovedUtc = utcNow;
    }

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
