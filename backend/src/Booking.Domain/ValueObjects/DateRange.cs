using Booking.Domain.Common;
using Booking.Domain.Entities;

namespace Booking.Domain.ValueObjects;

public sealed record DateRange
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    private DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    public static Result<DateRange> Create(DateTimeOffset start, DateTimeOffset end)
    {
        var startUtc = start.ToUniversalTime();
        var endUtc = end.ToUniversalTime();

        if (startUtc >= endUtc)
        {
            return Result.Failure<DateRange>(BookingErrors.InvalidDateRange);
        }

        return Result.Success(new DateRange(startUtc, endUtc));
    }

    /// <summary>
    /// Half-open interval [Start, End) overlap check.
    /// Adjacent intervals (e.g. 10:00-11:00 and 11:00-12:00) do not overlap.
    /// </summary>
    public bool Overlaps(DateRange other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Start < other.End && other.Start < End;
    }
}
