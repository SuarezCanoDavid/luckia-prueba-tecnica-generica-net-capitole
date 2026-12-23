using Booking.Domain.Entities;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Domain.Tests;

public class BookingFilterSpecTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static BookingEntity CreateBooking(
        string resourceId,
        int startHour, int startMinute,
        int endHour, int endMinute)
    {
        var clock = new StubTimeProvider(BaseNow);
        var resource = ResourceId.Create(resourceId).Value;
        var customer = Customer.Create("Alice Smith", "alice@example.com").Value;
        var period = DateRange.Create(
            new DateTimeOffset(2026, 12, 1, startHour, startMinute, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, endHour, endMinute, 0, TimeSpan.Zero)).Value;

        return BookingEntity.Create(resource, customer, period, clock).Value;
    }

    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 1, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void Criteria_WithNoFilters_MatchesAllBookings()
    {
        var booking = CreateBooking("Room-A", 10, 0, 11, 0);
        var spec = new BookingFilterSpec();

        Assert.True(spec.Criteria.Compile()(booking));
    }

    [Fact]
    public void Criteria_WithResourceFilter_MatchesOnlySameResource()
    {
        var roomA = CreateBooking("Room-A", 10, 0, 11, 0);
        var roomB = CreateBooking("Room-B", 10, 0, 11, 0);
        var spec = new BookingFilterSpec(resourceId: ResourceId.Create("Room-A").Value);
        var predicate = spec.Criteria.Compile();

        Assert.True(predicate(roomA));
        Assert.False(predicate(roomB));
    }

    [Theory]
    [InlineData(10, 0, 11, 0, 10, 30, 11, 30, true)]  // Partial overlap (right)
    [InlineData(10, 30, 11, 30, 10, 0, 11, 0, true)]  // Partial overlap (left)
    [InlineData(10, 0, 12, 0, 10, 30, 11, 30, true)]  // Booking encloses filter
    [InlineData(10, 30, 11, 0, 10, 0, 12, 0, true)]   // Filter encloses booking
    [InlineData(10, 0, 11, 0, 11, 0, 12, 0, false)]   // Adjacent (booking before filter)
    [InlineData(11, 0, 12, 0, 10, 0, 11, 0, false)]   // Adjacent (booking after filter)
    [InlineData(10, 0, 11, 0, 12, 0, 13, 0, false)]   // Disjoint
    public void Criteria_WithDateRange_MatchesOnlyIntersectingHalfOpenIntervals(
        int bStartH, int bStartM, int bEndH, int bEndM,
        int fFromH, int fFromM, int fToH, int fToM,
        bool expectedMatch)
    {
        var booking = CreateBooking("Room-A", bStartH, bStartM, bEndH, bEndM);
        var spec = new BookingFilterSpec(
            from: At(fFromH, fFromM),
            to: At(fToH, fToM));

        Assert.Equal(expectedMatch, spec.Criteria.Compile()(booking));
    }

    [Fact]
    public void Criteria_WithFromOnly_ExcludesBookingsEndingAtOrBeforeFrom()
    {
        var endsAtFrom = CreateBooking("Room-A", 9, 0, 10, 0);
        var overlapsFrom = CreateBooking("Room-A", 9, 30, 10, 30);
        var spec = new BookingFilterSpec(from: At(10));
        var predicate = spec.Criteria.Compile();

        Assert.False(predicate(endsAtFrom));
        Assert.True(predicate(overlapsFrom));
    }

    [Fact]
    public void Criteria_WithToOnly_ExcludesBookingsStartingAtOrAfterTo()
    {
        var overlapsTo = CreateBooking("Room-A", 10, 30, 11, 30);
        var startsAtTo = CreateBooking("Room-A", 11, 0, 12, 0);
        var spec = new BookingFilterSpec(to: At(11));
        var predicate = spec.Criteria.Compile();

        Assert.True(predicate(overlapsTo));
        Assert.False(predicate(startsAtTo));
    }

    [Fact]
    public void Criteria_WithResourceAndDateRange_AppliesBothFilters()
    {
        var match = CreateBooking("Room-A", 10, 30, 11, 30);
        var wrongResource = CreateBooking("Room-B", 10, 30, 11, 30);
        var adjacent = CreateBooking("Room-A", 11, 0, 12, 0);

        var spec = new BookingFilterSpec(
            resourceId: ResourceId.Create("Room-A").Value,
            from: At(10),
            to: At(11));

        var predicate = spec.Criteria.Compile();

        Assert.True(predicate(match));
        Assert.False(predicate(wrongResource));
        Assert.False(predicate(adjacent));
    }
}
