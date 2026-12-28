using Liber.Domain.Common;

namespace Liber.Domain.Catalog;

public sealed record AuthorInfo(
    string FullName, string? BioAz, string? BioEn, string? CountryCode, PartialDate Birth, PartialDate Death);

public sealed class Author : BaseEntity
{
    private Author() { }

    public Author(string slug, AuthorInfo info, bool isApproved)
    {
        Slug = slug;
        IsApproved = isApproved;
        Update(info);
    }

    public string Slug { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string SearchName { get; private set; } = string.Empty;
    public string? BioAz { get; private set; }
    public string? BioEn { get; private set; }
    public string? CountryCode { get; private set; }
    public string? PhotoKey { get; set; }
    public short? BirthYear { get; private set; }
    public byte? BirthMonth { get; private set; }
    public byte? BirthDay { get; private set; }
    public short? DeathYear { get; private set; }
    public byte? DeathMonth { get; private set; }
    public byte? DeathDay { get; private set; }

    /// <summary>False while the author exists only as a suggestion on a book that is not approved yet.</summary>
    public bool IsApproved { get; private set; }

    public void Approve() => IsApproved = true;

    public void Update(AuthorInfo info)
    {
        FullName = info.FullName;
        SearchName = SearchText.Fold(info.FullName);
        BioAz = info.BioAz;
        BioEn = info.BioEn;
        CountryCode = info.CountryCode;
        (BirthYear, BirthMonth, BirthDay) = ((short?)info.Birth.Year, (byte?)info.Birth.Month, (byte?)info.Birth.Day);
        (DeathYear, DeathMonth, DeathDay) = ((short?)info.Death.Year, (byte?)info.Death.Month, (byte?)info.Death.Day);
    }
}
