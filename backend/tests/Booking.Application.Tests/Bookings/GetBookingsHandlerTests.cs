using Booking.Application.Bookings.Queries.GetBookings;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Bookings;

public class GetBookingsHandlerTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static BookingEntity CreateBooking(
        string resourceId,
        int startHour, int startMinute,
        int endHour, int endMinute,
        TimeProvider clock)
    {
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
    public async Task Handle_WithDefaultQuery_ReturnsAllSortedByStartAscending()
    {
        var queries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var late = CreateBooking("Room-A", 14, 0, 15, 0, clock);
        var early = CreateBooking("Room-B", 9, 0, 10, 0, clock);
        var middle = CreateBooking("Room-A", 11, 0, 12, 0, clock);

        queries.Add(late);
        queries.Add(early);
        queries.Add(middle);

        var handler = new GetBookingsHandler(queries);
        var result = await handler.Handle(new GetBookingsQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.TotalCount);
        Assert.Equal(1, result.Value.Page);
        Assert.Equal(20, result.Value.PageSize);
        Assert.Equal(
            [early.Id.Value, middle.Id.Value, late.Id.Value],
            result.Value.Items.Select(b => b.Id).ToArray());
    }

    [Fact]
    public async Task Handle_WithResourceAndIntersectingRange_ReturnsOnlyMatchingBookings()
    {
        var queries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var intersecting = CreateBooking("Room-A", 10, 30, 11, 30, clock);
        var adjacent = CreateBooking("Room-A", 11, 0, 12, 0, clock);
        var otherResource = CreateBooking("Room-B", 10, 30, 11, 30, clock);

        queries.Add(intersecting);
        queries.Add(adjacent);
        queries.Add(otherResource);

        var handler = new GetBookingsHandler(queries);
        var query = new GetBookingsQuery
        {
            ResourceId = "Room-A",
            From = At(10),
            To = At(11)
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalCount);
        var item = Assert.Single(result.Value.Items);
        Assert.Equal(intersecting.Id.Value, item.Id);
    }

    [Fact]
    public async Task Handle_WithPagination_SlicesPageAndPreservesTotalCount()
    {
        var queries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var b1 = CreateBooking("Room-A", 9, 0, 10, 0, clock);
        var b2 = CreateBooking("Room-A", 10, 0, 11, 0, clock);
        var b3 = CreateBooking("Room-A", 11, 0, 12, 0, clock);
        var b4 = CreateBooking("Room-A", 12, 0, 13, 0, clock);
        var b5 = CreateBooking("Room-A", 13, 0, 14, 0, clock);

        queries.Add(b1);
        queries.Add(b2);
        queries.Add(b3);
        queries.Add(b4);
        queries.Add(b5);

        var handler = new GetBookingsHandler(queries);
        var query = new GetBookingsQuery
        {
            Page = 2,
            PageSize = 2
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.TotalCount);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(2, result.Value.PageSize);
        Assert.Equal(
            [b3.Id.Value, b4.Id.Value],
            result.Value.Items.Select(b => b.Id).ToArray());
    }

    [Fact]
    public async Task Handle_WithDescendingStartSort_ReturnsItemsDescending()
    {
        var queries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var early = CreateBooking("Room-A", 9, 0, 10, 0, clock);
        var late = CreateBooking("Room-A", 12, 0, 13, 0, clock);

        queries.Add(early);
        queries.Add(late);

        var handler = new GetBookingsHandler(queries);
        var result = await handler.Handle(new GetBookingsQuery { Sort = "-start" });

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [late.Id.Value, early.Id.Value],
            result.Value.Items.Select(b => b.Id).ToArray());
    }

    [Fact]
    public async Task Handle_WithDescendingCreatedAtSort_ReturnsNewestFirst()
    {
        var queries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var first = CreateBooking("Room-A", 12, 0, 13, 0, clock);

        clock.Advance(TimeSpan.FromMinutes(10));
        var second = CreateBooking("Room-A", 9, 0, 10, 0, clock);

        queries.Add(first);
        queries.Add(second);

        var handler = new GetBookingsHandler(queries);
        var result = await handler.Handle(new GetBookingsQuery { Sort = "-createdAt" });

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [second.Id.Value, first.Id.Value],
            result.Value.Items.Select(b => b.Id).ToArray());
    }

    [Fact]
    public async Task Handle_WithFromNotEarlierThanTo_ReturnsInvalidDateRange()
    {
        var queries = new InMemoryBookingQueries();
        var handler = new GetBookingsHandler(queries);
        var query = new GetBookingsQuery
        {
            From = At(12),
            To = At(11)
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidDateRange, result.Error);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Handle_WithInvalidPagination_ReturnsInvalidPagination(int page, int pageSize)
    {
        var queries = new InMemoryBookingQueries();
        var handler = new GetBookingsHandler(queries);
        var query = new GetBookingsQuery
        {
            Page = page,
            PageSize = pageSize
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidPagination, result.Error);
    }

    [Fact]
    public async Task Handle_WithUnsupportedSort_ReturnsInvalidSort()
    {
        var queries = new InMemoryBookingQueries();
        var handler = new GetBookingsHandler(queries);
        var result = await handler.Handle(new GetBookingsQuery { Sort = "unknownField" });

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidSort, result.Error);
    }
}
