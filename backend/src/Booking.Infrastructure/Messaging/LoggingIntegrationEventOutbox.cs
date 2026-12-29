using Booking.Application.Ports;
using Microsoft.Extensions.Logging;

namespace Booking.Infrastructure.Messaging;

public sealed class LoggingIntegrationEventOutbox(ILogger<LoggingIntegrationEventOutbox> logger) : IIntegrationEventOutbox
{
    public Task EnqueueAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        logger.LogInformation("Enqueued integration event {EventType}", typeof(TEvent).Name);

        return Task.CompletedTask;
    }
}
