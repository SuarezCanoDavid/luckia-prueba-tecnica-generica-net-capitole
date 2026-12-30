using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Booking.Notifications.Worker.Persistence;

public sealed class NotificationsDbContextFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__BookingsDb")
            ?? "Host=localhost;Port=5432;Database=bookings;Username=bookings;Password=bookings";

        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.SchemaName))
            .Options;

        return new NotificationsDbContext(options);
    }
}
