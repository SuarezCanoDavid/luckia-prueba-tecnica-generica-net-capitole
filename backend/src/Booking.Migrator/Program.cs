using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

const string defaultConnectionString =
    "Host=localhost;Port=5432;Database=bookings;Username=bookings;Password=bookings";

var connectionString =
    Environment.GetEnvironmentVariable("ConnectionStrings__BookingsDb")
    ?? defaultConnectionString;

var options = new DbContextOptionsBuilder<BookingsDbContext>()
    .UseNpgsql(
        connectionString,
        npgsql => npgsql.MigrationsAssembly(typeof(BookingsDbContext).Assembly.FullName))
    .Options;

await using var dbContext = new BookingsDbContext(options);

var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToList();

if (pendingMigrations.Count == 0)
{
    Console.WriteLine("Database is already up to date. No pending migrations.");

    return;
}

Console.WriteLine($"Applying {pendingMigrations.Count} pending migration(s): {string.Join(", ", pendingMigrations)}");

await dbContext.Database.MigrateAsync();

Console.WriteLine("Database migrations applied successfully.");
