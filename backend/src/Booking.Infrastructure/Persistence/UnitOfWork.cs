using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Infrastructure.Persistence;

public sealed class UnitOfWork(
    BookingsDbContext dbContext,
    IMessageBus messageBus,
    IDbContextOutbox dbContextOutbox) : IUnitOfWork
{
    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var domainEvents = CollectAndClearDomainEvents();

        // Enroll the DbContext so any integration events enqueued by domain event handlers
        // are persisted to Wolverine's outbox table in the exact same PostgreSQL transaction.
        dbContextOutbox.Enroll(dbContext);

        foreach (var domainEvent in domainEvents)
        {
            await messageBus.InvokeAsync(domainEvent, cancellationToken);
        }

        try
        {
            await dbContextOutbox.SaveChangesAndFlushMessagesAsync(cancellationToken);

            return Result.Success();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return Result.Failure(BookingErrors.Overlap);
        }
    }

    private List<IDomainEvent> CollectAndClearDomainEvents()
    {
        var events = new List<IDomainEvent>();

        foreach (var entry in dbContext.ChangeTracker.Entries<BookingEntity>())
        {
            var aggregate = entry.Entity;

            if (aggregate.DomainEvents.Count == 0)
            {
                continue;
            }

            events.AddRange(aggregate.DomainEvents);
            aggregate.ClearDomainEvents();
        }

        return events;
    }
}
