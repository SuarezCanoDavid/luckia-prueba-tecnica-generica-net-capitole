using Booking.Application.Bookings.EventHandlers;
using Booking.Application.Ports;
using Booking.Contracts.Events;
using Booking.Domain.Events;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Tests.Bookings;

public class BookingEventHandlerTests
{
    [Fact]
    public async Task BookingConfirmedHandler_TranslatesDomainEventWithCorrelationId()
    {
        var outbox = new FakeIntegrationEventOutbox();
        var correlationContext = new FakeCorrelationContext("corr-confirmed-1");
        var handler = new BookingConfirmedHandler(outbox, correlationContext);

        var bookingId = BookingId.New();
        var resourceId = ResourceId.Create("Room-A").Value;
        var email = Email.Create("alice@example.com").Value;
        var start = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);
        var period = DateRange.Create(start, start.AddHours(1)).Value;
        var occurredAt = start.AddHours(-1);

        var domainEvent = new BookingConfirmed
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = occurredAt,
            BookingId = bookingId,
            ResourceId = resourceId,
            Period = period,
            CustomerEmail = email
        };

        await handler.Handle(domainEvent, CancellationToken.None);

        var enqueued = Assert.Single(outbox.Events);
        var integrationEvent = Assert.IsType<BookingConfirmedV1>(enqueued);
        Assert.Equal(domainEvent.EventId, integrationEvent.EventId);
        Assert.Equal(occurredAt, integrationEvent.OccurredAtUtc);
        Assert.Equal("corr-confirmed-1", integrationEvent.CorrelationId);
        Assert.Equal(bookingId.Value, integrationEvent.BookingId);
        Assert.Equal(resourceId.Value, integrationEvent.ResourceId);
        Assert.Equal(period.Start, integrationEvent.Start);
        Assert.Equal(period.End, integrationEvent.End);
        Assert.Equal(email.Value, integrationEvent.CustomerEmail);
    }

    [Fact]
    public async Task BookingCancelledHandler_TranslatesDomainEventWithReasonAndCorrelationId()
    {
        var outbox = new FakeIntegrationEventOutbox();
        var correlationContext = new FakeCorrelationContext("corr-cancelled-1");
        var handler = new BookingCancelledHandler(outbox, correlationContext);

        var bookingId = BookingId.New();
        var resourceId = ResourceId.Create("Room-B").Value;
        var email = Email.Create("bob@example.com").Value;
        var start = new DateTimeOffset(2026, 12, 30, 14, 0, 0, TimeSpan.Zero);
        var period = DateRange.Create(start, start.AddHours(2)).Value;
        var occurredAt = start.AddHours(-1);

        var domainEvent = new BookingCancelled
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = occurredAt,
            BookingId = bookingId,
            ResourceId = resourceId,
            Period = period,
            CustomerEmail = email,
            Reason = "Schedule changed"
        };

        await handler.Handle(domainEvent, CancellationToken.None);

        var enqueued = Assert.Single(outbox.Events);
        var integrationEvent = Assert.IsType<BookingCancelledV1>(enqueued);
        Assert.Equal(domainEvent.EventId, integrationEvent.EventId);
        Assert.Equal(occurredAt, integrationEvent.OccurredAtUtc);
        Assert.Equal("corr-cancelled-1", integrationEvent.CorrelationId);
        Assert.Equal(bookingId.Value, integrationEvent.BookingId);
        Assert.Equal(resourceId.Value, integrationEvent.ResourceId);
        Assert.Equal(period.Start, integrationEvent.Start);
        Assert.Equal(period.End, integrationEvent.End);
        Assert.Equal(email.Value, integrationEvent.CustomerEmail);
        Assert.Equal("Schedule changed", integrationEvent.Reason);
    }

    private sealed class FakeIntegrationEventOutbox : IIntegrationEventOutbox
    {
        public List<object> Events { get; } = [];

        public Task EnqueueAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
            where TEvent : class
        {
            Events.Add(integrationEvent);

            return Task.CompletedTask;
        }
    }

    private sealed class FakeCorrelationContext(string correlationId) : ICorrelationContext
    {
        public string CorrelationId { get; } = correlationId;
    }
}
