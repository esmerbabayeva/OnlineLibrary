using Liber.Application.Statistics;

namespace Liber.UnitTests;

public class StatisticsTests
{
    [Fact]
    public void Quiet_months_are_shown_as_zero_in_calendar_order()
    {
        var months = StatisticsService.FillGaps(new DateOnly(2026, 2, 1), [new("2027-01", 3, 1, 2), new("2026-02", 1, 0, 0)]);
        Assert.Equal(StatisticsService.MonthCount, months.Count);
        Assert.Equal(new MonthlyActivity("2026-02", 1, 0, 0), months[0]);
        Assert.Equal(new MonthlyActivity("2026-12", 0, 0, 0), months[10]);
        Assert.Equal(new MonthlyActivity("2027-01", 3, 1, 2), months[11]);
    }
}
