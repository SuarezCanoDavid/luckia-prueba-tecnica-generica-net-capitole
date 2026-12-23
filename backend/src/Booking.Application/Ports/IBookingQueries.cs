using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookings;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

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

    /// <summary>
    /// Retrieves a paginated, sorted list of booking read models matching the given
    /// <paramref name="specification"/> using non-tracking projection.
    /// </summary>
    Task<PagedResult<BookingDto>> GetPagedAsync(
        ISpecification<BookingEntity> specification,
        BookingSort sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
