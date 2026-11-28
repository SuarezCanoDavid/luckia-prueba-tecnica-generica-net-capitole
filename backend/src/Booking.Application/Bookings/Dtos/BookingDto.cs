using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Bookings.Dtos;

public sealed record BookingDto(
    Guid Id,
    string ResourceId,
    CustomerDto Customer,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason)
{
    public static BookingDto FromDomain(BookingEntity booking) => new(
        booking.Id.Value,
        booking.ResourceId.Value,
        new CustomerDto(booking.Customer.Name, booking.Customer.Email.Value),
        booking.Period.Start,
        booking.Period.End,
        booking.Status.ToString(),
        booking.CreatedAt,
        booking.ConfirmedAt,
        booking.CancelledAt,
        booking.CancellationReason);
}

