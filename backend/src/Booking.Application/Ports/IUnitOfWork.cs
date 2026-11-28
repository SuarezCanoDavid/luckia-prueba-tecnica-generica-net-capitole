using Booking.Domain.Common;

namespace Booking.Application.Ports;

/// <summary>
/// Outbound transaction boundary port ensuring a single atomic commit per command.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Dispatches domain events from tracked aggregates, stages any resulting integration events
    /// into the transactional outbox, and commits all pending changes in a single database transaction.
    /// Returns a failed <see cref="Result"/> if a database-level concurrency/overlap constraint is violated.
    /// </summary>
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}
