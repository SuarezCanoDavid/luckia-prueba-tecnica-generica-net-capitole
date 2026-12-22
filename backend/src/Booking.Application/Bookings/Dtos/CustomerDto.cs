namespace Booking.Application.Bookings.Dtos;

public sealed record CustomerDto
{
    public required string Name { get; init; }
    public required string Email { get; init; }
}
