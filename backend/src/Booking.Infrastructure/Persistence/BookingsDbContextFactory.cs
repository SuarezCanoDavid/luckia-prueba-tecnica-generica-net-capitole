using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Booking.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for <see cref="BookingsDbContext"/> so <c>dotnet ef migrations</c>
/// can run directly against <c>Booking.Infrastructure</c> without requiring EF design packages in <c>Booking.Api</c>.
/// </summary>
public sealed class BookingsDbContextFactory : IDesignTimeDbContextFactory<BookingsDbContext>
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=bookings;Username=bookings;Password=bookings";

    public BookingsDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__BookingsDb")
            ?? DefaultConnectionString;

        var optionsBuilder = new DbContextOptionsBuilder<BookingsDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(BookingsDbContext).Assembly.FullName));

        return new BookingsDbContext(optionsBuilder.Options);
    }
}
