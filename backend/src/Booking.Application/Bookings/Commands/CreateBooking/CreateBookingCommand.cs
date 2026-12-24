using Booking.Application.Common;

namespace Booking.Application.Bookings.Commands.CreateBooking;

public sealed record CreateBookingCommand : ICommand
{
    public required string ResourceId { get; init; }
    public required string CustomerName { get; init; }
    public required string CustomerEmail { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
