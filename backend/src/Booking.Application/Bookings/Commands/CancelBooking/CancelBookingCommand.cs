namespace Booking.Application.Bookings.Commands.CancelBooking;

public sealed record CancelBookingCommand
{
    public required Guid BookingId { get; init; }
    public string? Reason { get; init; }
}
