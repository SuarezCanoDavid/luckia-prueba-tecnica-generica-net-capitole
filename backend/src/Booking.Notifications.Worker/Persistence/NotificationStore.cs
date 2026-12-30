using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Booking.Notifications.Worker.Persistence;

public sealed class NotificationStore(NotificationsDbContext dbContext)
{
    public async Task<bool> TryInsertAsync(NotificationRecord record, CancellationToken cancellationToken)
    {
        dbContext.Notifications.Add(record);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(record).State = EntityState.Detached;

            return false;
        }
    }
}
