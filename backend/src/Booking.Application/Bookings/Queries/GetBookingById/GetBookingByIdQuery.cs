namespace Booking.Application.Bookings.Queries.GetBookingById;

public sealed record GetBookingByIdQuery
{
    public required Guid BookingId { get; init; }
}
