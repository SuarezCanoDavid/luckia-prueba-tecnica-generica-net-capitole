using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Tests.Fakes;

internal sealed class InMemoryBookingQueries : IBookingQueries
{
    private readonly List<BookingDto> _bookings = [];

    public void Add(BookingDto booking) => _bookings.Add(booking);

    public Task<BookingDto?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_bookings.FirstOrDefault(booking => booking.Id == id.Value));
}
