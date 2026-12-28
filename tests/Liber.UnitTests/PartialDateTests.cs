using Liber.Domain.Common;

namespace Liber.UnitTests;

public class PartialDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Theory]
    [InlineData(null, null, null, true)]
    [InlineData(1141, null, null, true)]
    [InlineData(-384, null, null, true)]
    [InlineData(2024, 2, 29, true)]
    [InlineData(2026, 12, 29, true)]
    [InlineData(2023, 2, 29, false)]
    [InlineData(1900, 13, null, false)]
    [InlineData(1900, null, 5, false)]
    [InlineData(null, 5, 5, false)]
    [InlineData(0, null, null, false)]
    [InlineData(2027, null, null, false)]
    [InlineData(2026, 12, 30, false)]
    public void Validity(int? year, int? month, int? day, bool expected) =>
        Assert.Equal(expected, new PartialDate(year, month, day).IsValid(Today));

    [Theory]
    [InlineData(1900, null, null, 1899, null, null, true)]
    [InlineData(1900, null, null, 1900, 5, 1, false)]
    [InlineData(1900, 5, 2, 1900, 5, 1, true)]
    [InlineData(-322, null, null, -384, null, null, true)]
    [InlineData(1900, null, null, null, null, null, false)]
    public void Comparison_uses_only_the_known_parts(int? y1, int? m1, int? d1, int? y2, int? m2, int? d2, bool expected) =>
        Assert.Equal(expected, new PartialDate(y1, m1, d1).IsAfter(new PartialDate(y2, m2, d2)));
}
