namespace Liber.Application.Common;

/// <summary>Days, months and years are counted by the clock in Baku.</summary>
public static class LibraryTime
{
    /// <summary>Baku has no daylight saving time.</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(4);

    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Offset).DateTime);

    /// <summary>The moment the given day begins in Baku.</summary>
    public static DateTime StartUtc(this DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - Offset;
}
