using Booking.Infrastructure.Persistence;
using Booking.Notifications.Worker.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

const string DefaultConnectionString =
    "Host=localhost;Port=5432;Database=bookings;Username=bookings;Password=bookings";

var connectionString = ResolveConnectionString();

await MigrateBookingsDatabaseAsync(connectionString);
await MigrateWolverineStorageAsync(args, connectionString);
await MigrateNotificationsDatabaseAsync(connectionString);

static string ResolveConnectionString()
{
    var envConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__BookingsDb");

    return envConnectionString ?? DefaultConnectionString;
}

static async Task MigrateBookingsDatabaseAsync(string connectionString)
{
    var migrationsAssembly = typeof(BookingsDbContext).Assembly.FullName;

    var options = new DbContextOptionsBuilder<BookingsDbContext>()
        .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(migrationsAssembly))
        .Options;

    await using var dbContext = new BookingsDbContext(options);

    await ApplyEfMigrationsAsync(dbContext, "Bookings");
}

static async Task MigrateWolverineStorageAsync(string[] args, string connectionString)
{
    // Apply Wolverine PostgreSQL outbox/inbox schema migrations here so Booking.Api never runs DDL.
    using var host = Host.CreateDefaultBuilder(args)
        .UseWolverine(wolverineOptions => wolverineOptions.PersistMessagesWithPostgresql(connectionString, "wolverine"))
        .Build();

    var messageStore = host.Services.GetRequiredService<IMessageStore>();

    Console.WriteLine("Applying Wolverine PostgreSQL storage migrations (schema 'wolverine')...");
    await messageStore.Admin.MigrateAsync();
    Console.WriteLine("Wolverine PostgreSQL storage migrations applied successfully.");
}

static async Task MigrateNotificationsDatabaseAsync(string connectionString)
{
    // Worker-owned schema 'notifications' with its own notifications.__EFMigrationsHistory table.
    var migrationsAssembly = typeof(NotificationsDbContext).Assembly.FullName;

    var options = new DbContextOptionsBuilder<NotificationsDbContext>()
        .UseNpgsql(
            connectionString,
            npgsql =>
            {
                npgsql.MigrationsAssembly(migrationsAssembly);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.SchemaName);
            })
        .Options;

    await using var dbContext = new NotificationsDbContext(options);

    await ApplyEfMigrationsAsync(dbContext, "Notifications");
}

static async Task ApplyEfMigrationsAsync(DbContext dbContext, string databaseName)
{
    var pending = await dbContext.Database.GetPendingMigrationsAsync();
    var pendingMigrations = pending.ToList();

    if (pendingMigrations.Count == 0)
    {
        Console.WriteLine($"{databaseName} database is already up to date. No pending migrations.");

        return;
    }

    var migrationList = string.Join(", ", pendingMigrations);
    Console.WriteLine($"Applying {pendingMigrations.Count} pending {databaseName} migration(s): {migrationList}");

    await dbContext.Database.MigrateAsync();

    Console.WriteLine($"{databaseName} database migrations applied successfully.");
}
