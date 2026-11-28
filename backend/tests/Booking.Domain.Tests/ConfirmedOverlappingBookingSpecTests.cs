using Booking.Domain.Entities;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Domain.Tests;

public class ConfirmedOverlappingBookingSpecTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static BookingEntity CreateBooking(
        string resourceId,
        int startHour, int startMinute,
        int endHour, int endMinute,
        BookingStatus targetStatus)
    {
        var clock = new StubTimeProvider(BaseNow);
        var resource = ResourceId.Create(resourceId).Value;
        var customer = Customer.Create("Alice Smith", "alice@example.com").Value;
        var period = DateRange.Create(
            new DateTimeOffset(2026, 12, 1, startHour, startMinute, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, endHour, endMinute, 0, TimeSpan.Zero)).Value;

        var booking = BookingEntity.Create(resource, customer, period, clock).Value;

        if (targetStatus == BookingStatus.Confirmed)
        {
            booking.Confirm(clock);
        }
        else if (targetStatus == BookingStatus.Cancelled)
        {
            booking.Cancel("Cancelled in test", clock);
        }

        return booking;
    }

    private static DateRange Range(int startHour, int startMinute, int endHour, int endMinute) =>
        DateRange.Create(
            new DateTimeOffset(2026, 12, 1, startHour, startMinute, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, endHour, endMinute, 0, TimeSpan.Zero)).Value;

    [Fact]
    public void Criteria_MatchesConfirmedOverlappingBookingOnSameResource()
    {
        var existing = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var spec = new ConfirmedOverlappingBookingSpec(
            ResourceId.Create("Room-A").Value,
            Range(10, 30, 11, 30));

        Assert.True(spec.Criteria.Compile()(existing));
    }

    [Fact]
    public void Criteria_DoesNotMatchAdjacentConfirmedBooking()
    {
        var existing = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var spec = new ConfirmedOverlappingBookingSpec(
            ResourceId.Create("Room-A").Value,
            Range(11, 0, 12, 0));

        Assert.False(spec.Criteria.Compile()(existing));
    }

    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Cancelled)]
    public void Criteria_DoesNotMatchNonConfirmedBooking(BookingStatus status)
    {
        var existing = CreateBooking("Room-A", 10, 0, 11, 0, status);
        var spec = new ConfirmedOverlappingBookingSpec(
            ResourceId.Create("Room-A").Value,
            Range(10, 30, 11, 30));

        Assert.False(spec.Criteria.Compile()(existing));
    }

    [Fact]
    public void Criteria_DoesNotMatchDifferentResource()
    {
        var existing = CreateBooking("Room-B", 10, 0, 11, 0, BookingStatus.Confirmed);
        var spec = new ConfirmedOverlappingBookingSpec(
            ResourceId.Create("Room-A").Value,
            Range(10, 30, 11, 30));

        Assert.False(spec.Criteria.Compile()(existing));
    }

    [Fact]
    public void Criteria_ExcludesSpecifiedBookingId()
    {
        var existing = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var spec = new ConfirmedOverlappingBookingSpec(
            ResourceId.Create("Room-A").Value,
            Range(10, 0, 11, 0),
            excludeId: existing.Id);

        Assert.False(spec.Criteria.Compile()(existing));
    }
}
