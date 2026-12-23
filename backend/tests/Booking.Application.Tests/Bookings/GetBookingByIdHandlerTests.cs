using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookingById;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Bookings;

public class GetBookingByIdHandlerTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_WhenBookingExists_ReturnsBookingDto()
    {
        var bookingQueries = new InMemoryBookingQueries();
        var clock = new StubTimeProvider(BaseNow);
        var booking = BookingEntity.Create(
            ResourceId.Create("Room-A").Value,
            Customer.Create("Alice Smith", "alice@example.com").Value,
            DateRange.Create(BaseNow.AddHours(1), BaseNow.AddHours(2)).Value,
            clock).Value;

        bookingQueries.Add(booking);

        var expected = BookingDto.FromDomain(booking);
        var handler = new GetBookingByIdHandler(bookingQueries);
        var query = new GetBookingByIdQuery
        {
            BookingId = booking.Id.Value
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ReturnsNotFound()
    {
        var bookingQueries = new InMemoryBookingQueries();
        var handler = new GetBookingByIdHandler(bookingQueries);
        var query = new GetBookingByIdQuery
        {
            BookingId = Guid.CreateVersion7()
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_WithEmptyBookingId_ReturnsInvalidBookingId()
    {
        var bookingQueries = new InMemoryBookingQueries();
        var handler = new GetBookingByIdHandler(bookingQueries);
        var query = new GetBookingByIdQuery
        {
            BookingId = Guid.Empty
        };

        var result = await handler.Handle(query);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidBookingId, result.Error);
    }
}
