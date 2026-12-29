using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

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
    Console.WriteLine("Database is already up to date. No pending EF Core migrations.");
}
else
{
    Console.WriteLine($"Applying {pendingMigrations.Count} pending migration(s): {string.Join(", ", pendingMigrations)}");

    await dbContext.Database.MigrateAsync();

    Console.WriteLine("EF Core migrations applied successfully.");
}

// Apply Wolverine PostgreSQL outbox/inbox schema migrations in the same Migrator process
// so Booking.Api never runs DDL on startup.
using var host = Host.CreateDefaultBuilder(args)
    .UseWolverine(wolverineOptions => wolverineOptions.PersistMessagesWithPostgresql(connectionString, "wolverine"))
    .Build();

var messageStore = host.Services.GetRequiredService<IMessageStore>();

Console.WriteLine("Applying Wolverine PostgreSQL storage migrations (schema 'wolverine')...");
await messageStore.Admin.MigrateAsync();
Console.WriteLine("Wolverine PostgreSQL storage migrations applied successfully.");
