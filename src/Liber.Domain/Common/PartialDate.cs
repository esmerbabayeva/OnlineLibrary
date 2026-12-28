namespace Liber.Domain.Common;

/// <summary>A date that may be known only to the year or month. Years before the common era are negative.</summary>
public readonly record struct PartialDate(int? Year, int? Month, int? Day)
{
    public const int EarliestYear = -3000;

    public bool IsEmpty => Year is null && Month is null && Day is null;

    public bool IsValid(DateOnly today)
    {
        if (IsEmpty) return true;
        if (Year is not { } year || year is 0 or < EarliestYear) return false;
        if (Month is null) return Day is null && year <= today.Year;
        if (Month is < 1 or > 12) return false;
        if (Day is { } day && (day < 1 || day > DateTime.DaysInMonth(year > 0 && year <= 9999 ? year : 4, Month.Value))) return false;
        return !IsAfter(new PartialDate(today.Year, today.Month, today.Day));
    }

    /// <summary>Compares only the parts both dates know.</summary>
    public bool IsAfter(PartialDate other)
    {
        if (Year is null || other.Year is null) return false;
        if (Year != other.Year) return Year > other.Year;
        if (Month is null || other.Month is null) return false;
        if (Month != other.Month) return Month > other.Month;
        return Day is not null && other.Day is not null && Day > other.Day;
    }
}
