namespace Booking.Application.Bookings.Queries.GetBookings;

public sealed record GetBookingsQuery
{
    public string? ResourceId { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Sort { get; init; }
}
