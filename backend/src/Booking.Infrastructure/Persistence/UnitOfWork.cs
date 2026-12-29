using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wolverine;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Infrastructure.Persistence;

public sealed class UnitOfWork(
    BookingsDbContext dbContext,
    IMessageBus messageBus) : IUnitOfWork
{
    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var domainEvents = CollectAndClearDomainEvents();

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return Result.Failure(BookingErrors.Overlap);
        }

        foreach (var domainEvent in domainEvents)
        {
            await messageBus.InvokeAsync(domainEvent, cancellationToken);
        }

        return Result.Success();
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
