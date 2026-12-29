namespace Booking.Contracts.Events;

public sealed record BookingCancelledV1
{
    public required Guid EventId { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
    public required string CorrelationId { get; init; }
    public required Guid BookingId { get; init; }
    public required string ResourceId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public required string CustomerEmail { get; init; }
    public string? Reason { get; init; }
}
