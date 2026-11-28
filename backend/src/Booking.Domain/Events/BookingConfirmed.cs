using Booking.Domain.Common;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Events;

public sealed record BookingConfirmed(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    BookingId BookingId,
    ResourceId ResourceId,
    DateRange Period,
    Email CustomerEmail) : IDomainEvent;
