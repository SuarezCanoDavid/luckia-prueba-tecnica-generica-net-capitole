using Booking.Domain.Events;
using Microsoft.Extensions.Logging;

namespace Booking.Application.Bookings.EventHandlers;

public sealed class BookingCreatedHandler(ILogger<BookingCreatedHandler> logger)
{
    public void Handle(BookingCreated domainEvent)
    {
        logger.LogInformation(
            "Booking {BookingId} created for resource {ResourceId}",
            domainEvent.BookingId.Value,
            domainEvent.ResourceId.Value);
    }
}
