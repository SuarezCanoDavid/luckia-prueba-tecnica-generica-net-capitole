using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Booking.Infrastructure.Persistence;

public sealed class UnitOfWork(BookingsDbContext dbContext) : IUnitOfWork
{
    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return Result.Failure(BookingErrors.Overlap);
        }
    }
}
