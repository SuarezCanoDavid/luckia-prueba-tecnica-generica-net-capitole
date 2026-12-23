namespace Booking.Api.Contracts;

public sealed record CancelBookingRequest
{
    public string? Reason { get; init; }
}
