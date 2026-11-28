using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Ports;

/// <summary>
/// Outbound persistence port for the <see cref="BookingEntity"/> aggregate root.
/// Intentionally aggregate-oriented and write-focused (never exposes <c>IQueryable</c>).
/// Changes are persisted via <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// Retrieves a tracked <see cref="BookingEntity"/> aggregate by its identifier, or <see langword="null"/> if not found.
    /// </summary>
    Task<BookingEntity?> GetByIdAsync(BookingId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages a new <see cref="BookingEntity"/> aggregate for insertion on the next unit-of-work commit.
    /// </summary>
    Task AddAsync(BookingEntity booking, CancellationToken cancellationToken = default);

    /// <summary>
    /// Evaluates the given <paramref name="specification"/> directly in the persistence store
    /// and returns <see langword="true"/> if at least one matching booking exists.
    /// </summary>
    Task<bool> AnyAsync(ISpecification<BookingEntity> specification, CancellationToken cancellationToken = default);
}
