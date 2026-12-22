using Booking.Domain.Common;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Events;

public sealed record BookingCancelled : IDomainEvent
{
    public required Guid EventId { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
    public required BookingId BookingId { get; init; }
    public required ResourceId ResourceId { get; init; }
    public required DateRange Period { get; init; }
    public required Email CustomerEmail { get; init; }
    public string? Reason { get; init; }
}
