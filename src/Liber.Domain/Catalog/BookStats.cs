namespace Liber.Domain.Catalog;

/// <summary>
/// Counters that change while people read. They stand apart from the book, so a download never makes an open edit form outdated.
/// </summary>
public sealed class BookStats
{
    /// <summary>New ratings are weighed against this many average ones, so a single five does not lead the list.</summary>
    public const int NeutralRatings = 5;
    public const decimal NeutralRating = 3.5m;

    public Guid BookId { get; private set; }
    public int RatingCount { get; private set; }
    public int RatingSum { get; private set; }
    public int DownloadCount { get; private set; }

    /// <summary>Calculated by the database from the count and the sum.</summary>
    public decimal RatingAverage { get; private set; }

    /// <inheritdoc cref="RatingAverage"/>
    public decimal RatingScore { get; private set; }
}
