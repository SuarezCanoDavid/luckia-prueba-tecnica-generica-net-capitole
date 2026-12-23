using Booking.Application.Bookings.Dtos;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Ports;

/// <summary>
/// Outbound read-side port for CQRS queries returning projected DTOs directly,
/// bypassing the write-side aggregate repository.
/// </summary>
public interface IBookingQueries
{
    /// <summary>
    /// Retrieves a booking read model by its identifier using non-tracking projection,
    /// or <see langword="null"/> if no booking exists with the specified identifier.
    /// </summary>
    Task<BookingDto?> GetByIdAsync(BookingId id, CancellationToken cancellationToken = default);
}
