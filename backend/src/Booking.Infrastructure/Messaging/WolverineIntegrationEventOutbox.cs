using Booking.Application.Ports;
using Wolverine.EntityFrameworkCore;

namespace Booking.Infrastructure.Messaging;

public sealed class WolverineIntegrationEventOutbox(IDbContextOutbox dbContextOutbox) : IIntegrationEventOutbox
{
    public async Task EnqueueAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        await dbContextOutbox.PublishAsync(integrationEvent);
    }
}
