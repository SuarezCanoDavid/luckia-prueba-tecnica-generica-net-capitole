namespace Booking.Notifications.Worker.Persistence;

public sealed class NotificationRecord
{
    public required Guid EventId { get; init; }
    public required string EventType { get; init; }
    public required string CorrelationId { get; init; }
    public required Guid BookingId { get; init; }
    public required string ResourceId { get; init; }
    public required DateTimeOffset StartAt { get; init; }
    public required DateTimeOffset EndAt { get; init; }
    public required string CustomerEmail { get; init; }
    public string? Reason { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
    public required DateTimeOffset ProcessedAtUtc { get; init; }
}
