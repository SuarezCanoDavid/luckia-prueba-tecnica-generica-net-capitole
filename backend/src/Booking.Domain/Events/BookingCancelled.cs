using Booking.Domain.Common;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Events;

public sealed record BookingCancelled(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    BookingId BookingId,
    ResourceId ResourceId,
    DateRange Period,
    Email CustomerEmail,
    string? Reason) : IDomainEvent;
