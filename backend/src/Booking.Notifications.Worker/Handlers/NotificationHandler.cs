using System.Diagnostics;
using Booking.Contracts.Events;
using Booking.Notifications.Worker.Persistence;

namespace Booking.Notifications.Worker.Handlers;

public sealed class NotificationHandler(NotificationStore notificationStore, ILogger<NotificationHandler> logger)
{
    public async Task Handle(BookingConfirmedV1 message, CancellationToken cancellationToken)
    {
        Activity.Current?.SetTag("correlation.id", message.CorrelationId);

        using (logger.BeginScope("CorrelationId:{CorrelationId}", message.CorrelationId))
        {
            var record = new NotificationRecord
            {
                EventId = message.EventId,
                EventType = nameof(BookingConfirmedV1),
                CorrelationId = message.CorrelationId,
                BookingId = message.BookingId,
                ResourceId = message.ResourceId,
                StartAt = message.Start.ToUniversalTime(),
                EndAt = message.End.ToUniversalTime(),
                CustomerEmail = message.CustomerEmail,
                Reason = null,
                OccurredAtUtc = message.OccurredAtUtc.ToUniversalTime(),
                ProcessedAtUtc = DateTimeOffset.UtcNow
            };

            var inserted = await notificationStore.TryInsertAsync(record, cancellationToken);

            if (!inserted)
            {
                logger.LogInformation(
                    "Duplicate event {EventType} ({EventId}) ignored for booking {BookingId}",
                    record.EventType,
                    record.EventId,
                    record.BookingId);

                return;
            }

            logger.LogInformation(
                "Simulated confirmation notification sent for booking {BookingId} (resource {ResourceId}, event {EventId})",
                record.BookingId,
                record.ResourceId,
                record.EventId);
        }
    }

    public async Task Handle(BookingCancelledV1 message, CancellationToken cancellationToken)
    {
        Activity.Current?.SetTag("correlation.id", message.CorrelationId);

        using (logger.BeginScope("CorrelationId:{CorrelationId}", message.CorrelationId))
        {
            var record = new NotificationRecord
            {
                EventId = message.EventId,
                EventType = nameof(BookingCancelledV1),
                CorrelationId = message.CorrelationId,
                BookingId = message.BookingId,
                ResourceId = message.ResourceId,
                StartAt = message.Start.ToUniversalTime(),
                EndAt = message.End.ToUniversalTime(),
                CustomerEmail = message.CustomerEmail,
                Reason = message.Reason,
                OccurredAtUtc = message.OccurredAtUtc.ToUniversalTime(),
                ProcessedAtUtc = DateTimeOffset.UtcNow
            };

            var inserted = await notificationStore.TryInsertAsync(record, cancellationToken);

            if (!inserted)
            {
                logger.LogInformation(
                    "Duplicate event {EventType} ({EventId}) ignored for booking {BookingId}",
                    record.EventType,
                    record.EventId,
                    record.BookingId);

                return;
            }

            logger.LogInformation(
                "Simulated cancellation notification sent for booking {BookingId} (resource {ResourceId}, event {EventId})",
                record.BookingId,
                record.ResourceId,
                record.EventId);
        }
    }
}
