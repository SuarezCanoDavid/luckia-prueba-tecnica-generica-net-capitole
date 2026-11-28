using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Tests;

public class DateRangeTests
{
    [Fact]
    public void Create_WithValidFutureRange_NormalizesToUtc()
    {
        var start = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.FromHours(2));
        var end = new DateTimeOffset(2026, 12, 1, 13, 0, 0, TimeSpan.FromHours(2));

        var result = DateRange.Create(start, end);

        Assert.True(result.IsSuccess);
        Assert.Equal(TimeSpan.Zero, result.Value.Start.Offset);
        Assert.Equal(TimeSpan.Zero, result.Value.End.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero), result.Value.Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 11, 0, 0, TimeSpan.Zero), result.Value.End);
    }

    [Fact]
    public void Create_WhenStartEqualsEnd_ReturnsInvalidDateRange()
    {
        var instant = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        var result = DateRange.Create(instant, instant);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidDateRange, result.Error);
    }

    [Fact]
    public void Create_WhenStartAfterEnd_ReturnsInvalidDateRange()
    {
        var start = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 12, 1, 11, 0, 0, TimeSpan.Zero);

        var result = DateRange.Create(start, end);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidDateRange, result.Error);
    }

    [Theory]
    [InlineData(10, 0, 11, 0, 10, 30, 11, 30, true)]  // Partial overlap (right)
    [InlineData(10, 30, 11, 30, 10, 0, 11, 0, true)]  // Partial overlap (left)
    [InlineData(10, 0, 12, 0, 10, 30, 11, 30, true)]  // Full containment
    [InlineData(10, 0, 11, 0, 10, 0, 11, 0, true)]    // Identical
    [InlineData(10, 0, 11, 0, 11, 0, 12, 0, false)]   // Adjacent (half-open [Start, End))
    [InlineData(11, 0, 12, 0, 10, 0, 11, 0, false)]   // Adjacent reversed
    [InlineData(10, 0, 11, 0, 12, 0, 13, 0, false)]   // Disjoint
    public void Overlaps_EvaluatesHalfOpenIntervalsCorrectly(
        int start1H, int start1M, int end1H, int end1M,
        int start2H, int start2M, int end2H, int end2M,
        bool expectedOverlap)
    {
        var range1 = DateRange.Create(
            new DateTimeOffset(2026, 12, 1, start1H, start1M, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, end1H, end1M, 0, TimeSpan.Zero)).Value;

        var range2 = DateRange.Create(
            new DateTimeOffset(2026, 12, 1, start2H, start2M, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, end2H, end2M, 0, TimeSpan.Zero)).Value;

        Assert.Equal(expectedOverlap, range1.Overlaps(range2));
    }
}
