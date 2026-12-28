using Liber.Domain.Common;

namespace Liber.Domain.Catalog;

public sealed class Category : BaseEntity
{
    public required string Slug { get; init; }
    public required string NameAz { get; set; }
    public required string NameEn { get; set; }
    public required string Icon { get; set; }
    public int SortOrder { get; set; }
}
