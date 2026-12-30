using Liber.Application.Common;
using Liber.Application.Reading;
using Liber.Domain.Community;

namespace Liber.UnitTests;

public class ReadingTests
{
    private static readonly DateTime First = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = First.AddDays(3);

    [Theory]
    [InlineData(null)]
    [InlineData(ReadingShelf.WantToRead)]
    public void Opening_a_book_puts_it_on_the_reading_list(ReadingShelf? shelf)
    {
        var place = new UserBook();
        place.MoveTo(shelf, First);
        place.StopAt(7, Later);
        Assert.Equal((ReadingShelf.Reading, Later, 7, Later), (place.Shelf, place.ShelvedUtc, place.LastPage, place.LastReadUtc));

        place.StopAt(9, Later.AddHours(1));
        Assert.Equal((Later, 9), (place.ShelvedUtc, place.LastPage));
    }

    [Fact]
    public void Finished_book_keeps_its_day_when_it_is_opened_or_marked_again()
    {
        var place = new UserBook();
        place.MoveTo(ReadingShelf.Finished, First);
        place.StopAt(2, Later);
        place.MoveTo(ReadingShelf.Finished, Later);
        Assert.Equal((ReadingShelf.Finished, First, 2), (place.Shelf, place.ShelvedUtc, place.LastPage));
    }

    [Fact]
    public void Leaving_the_lists_keeps_the_page()
    {
        var place = new UserBook();
        place.StopAt(5, First);
        place.MoveTo(null, Later);
        Assert.Null(place.Shelf);
        Assert.Null(place.ShelvedUtc);
        Assert.Equal(5, place.LastPage);
    }

    [Fact]
    public void Every_month_of_the_year_is_shown()
    {
        var months = ReadingService.FillGaps([new(12, 2, 300), new(3, 1, 90)]);
        Assert.Equal(Enumerable.Range(1, 12), months.Select(m => m.Month));
        Assert.Equal(new FinishedInMonth(3, 1, 90), months[2]);
        Assert.Equal(new FinishedInMonth(4, 0, 0), months[3]);
        Assert.Equal(new FinishedInMonth(12, 2, 300), months[11]);
    }

    [Theory]
    [InlineData("2026-12-31T19:59:59Z", 2026)]
    [InlineData("2026-12-31T20:00:00Z", 2027)]
    public void New_year_begins_at_midnight_in_Baku(string moment, int year)
    {
        var clock = new FixedClock(DateTimeOffset.Parse(moment, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(year, clock.Today().Year);
        Assert.Equal(new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc), new DateOnly(2027, 1, 1).StartUtc());
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
