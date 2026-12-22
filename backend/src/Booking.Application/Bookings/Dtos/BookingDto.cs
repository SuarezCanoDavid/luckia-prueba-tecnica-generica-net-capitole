using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Bookings.Dtos;

public sealed record BookingDto
{
    public required Guid Id { get; init; }
    public required string ResourceId { get; init; }
    public required CustomerDto Customer { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public required string Status { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ConfirmedAt { get; init; }
    public DateTimeOffset? CancelledAt { get; init; }
    public string? CancellationReason { get; init; }

    public static BookingDto FromDomain(BookingEntity booking) => new()
    {
        Id = booking.Id.Value,
        ResourceId = booking.ResourceId.Value,
        Customer = new CustomerDto
        {
            Name = booking.Customer.Name,
            Email = booking.Customer.Email.Value
        },
        Start = booking.Period.Start,
        End = booking.Period.End,
        Status = booking.Status.ToString(),
        CreatedAt = booking.CreatedAt,
        ConfirmedAt = booking.ConfirmedAt,
        CancelledAt = booking.CancelledAt,
        CancellationReason = booking.CancellationReason
    };
}
