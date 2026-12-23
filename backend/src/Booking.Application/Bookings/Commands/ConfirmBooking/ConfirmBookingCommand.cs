namespace Booking.Application.Bookings.Commands.ConfirmBooking;

public sealed record ConfirmBookingCommand
{
    public required Guid BookingId { get; init; }
}
