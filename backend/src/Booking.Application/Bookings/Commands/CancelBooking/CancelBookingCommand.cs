using Booking.Application.Common;

namespace Booking.Application.Bookings.Commands.CancelBooking;

public sealed record CancelBookingCommand : ICommand
{
    public required Guid BookingId { get; init; }
    public string? Reason { get; init; }
}
