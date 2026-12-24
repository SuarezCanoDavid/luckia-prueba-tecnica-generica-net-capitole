using Booking.Application.Common;

namespace Booking.Application.Bookings.Commands.ConfirmBooking;

public sealed record ConfirmBookingCommand : ICommand
{
    public required Guid BookingId { get; init; }
}
