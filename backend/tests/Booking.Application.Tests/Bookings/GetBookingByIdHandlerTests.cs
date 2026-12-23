using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookingById;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Entities;

namespace Booking.Application.Tests.Bookings;

public class GetBookingByIdHandlerTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_WhenBookingExists_ReturnsBookingDto()
    {
        var bookingQueries = new InMemoryBookingQueries();
        var expected = new BookingDto
        {
            Id = Guid.CreateVersion7(),
            ResourceId = "Room-A",
            Customer = new CustomerDto
            {
                Name = "Alice Smith",
                Email = "alice@example.com"
            },
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2),
            Status = nameof(BookingStatus.Pending),
            CreatedAt = BaseNow
        };

        bookingQueries.Add(expected);

        var handler = new GetBookingByIdHandler(bookingQueries);
        var query = new GetBookingByIdQuery
        {
            BookingId = expected.Id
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
