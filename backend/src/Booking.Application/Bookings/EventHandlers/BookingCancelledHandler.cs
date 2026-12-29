using Booking.Application.Ports;
using Booking.Contracts.Events;
using Booking.Domain.Events;

namespace Booking.Application.Bookings.EventHandlers;

public sealed class BookingCancelledHandler(IIntegrationEventOutbox outbox, ICorrelationContext correlationContext)
{
    public async Task Handle(BookingCancelled domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new BookingCancelledV1
        {
            EventId = domainEvent.EventId,
            OccurredAtUtc = domainEvent.OccurredAtUtc,
            CorrelationId = correlationContext.CorrelationId,
            BookingId = domainEvent.BookingId.Value,
            ResourceId = domainEvent.ResourceId.Value,
            Start = domainEvent.Period.Start,
            End = domainEvent.Period.End,
            CustomerEmail = domainEvent.CustomerEmail.Value,
            Reason = domainEvent.Reason
        };

        await outbox.EnqueueAsync(integrationEvent, cancellationToken);
    }
}
