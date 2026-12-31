using System.Text;
using System.Text.Json;
using Booking.Contracts.Events;
using Booking.Infrastructure.Persistence;
using JasperFx.CodeGeneration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Wolverine;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;

namespace Booking.Api.IntegrationTests;

public sealed class BookingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string PostgresUser = "bookings";
    private const string PostgresPassword = "bookings";
    private const string PostgresDatabase = "bookings";
    private const string RabbitUser = "bookings";
    private const string RabbitPassword = "bookings";
    private const string NotificationsQueue = "booking.notifications";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase(PostgresDatabase)
        .WithUsername(PostgresUser)
        .WithPassword(PostgresPassword)
        .Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

        var connectionString = _postgres.GetConnectionString();
        var rabbitPort = _rabbitMq.GetMappedPublicPort(5672).ToString();

        // Set environment variables before Program.cs runs so builder.Configuration
        // already contains Testcontainers values when UseBookingWolverine executes.
        Environment.SetEnvironmentVariable("ConnectionStrings__BookingsDb", connectionString);
        Environment.SetEnvironmentVariable("RabbitMq__Host", _rabbitMq.Hostname);
        Environment.SetEnvironmentVariable("RabbitMq__Port", rabbitPort);
        Environment.SetEnvironmentVariable("RabbitMq__Username", RabbitUser);
        Environment.SetEnvironmentVariable("RabbitMq__Password", RabbitPassword);
        Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", string.Empty);
        Environment.SetEnvironmentVariable("Wolverine__TypeLoadMode", nameof(TypeLoadMode.Dynamic));

        await ApplyMigrationsAsync(connectionString);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _rabbitMq.DisposeAsync().AsTask());
    }

    public async Task<BookingConfirmedV1?> WaitForBookingConfirmedEventAsync(Guid bookingId, TimeSpan timeout)
    {
        var factory = new ConnectionFactory
        {
            HostName = _rabbitMq.Hostname,
            Port = _rabbitMq.GetMappedPublicPort(5672),
            UserName = RabbitUser,
            Password = RabbitPassword
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        var deadline = DateTimeOffset.UtcNow + timeout;
        var unmatchedTags = new List<ulong>();

        try
        {
            while (DateTimeOffset.UtcNow < deadline)
            {
                var delivery = await channel.BasicGetAsync(NotificationsQueue, autoAck: false);

                if (delivery is null)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(150));

                    continue;
                }

                var json = Encoding.UTF8.GetString(delivery.Body.ToArray());
                var evt = JsonSerializer.Deserialize<BookingConfirmedV1>(json, JsonOptions);

                if (evt is not null && evt.BookingId == bookingId)
                {
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);

                    return evt;
                }

                unmatchedTags.Add(delivery.DeliveryTag);
            }
        }
        finally
        {
            foreach (var tag in unmatchedTags)
            {
                await channel.BasicNackAsync(tag, multiple: false, requeue: true);
            }
        }

        return null;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }

    private static async Task ApplyMigrationsAsync(string connectionString)
    {
        var migrationsAssembly = typeof(BookingsDbContext).Assembly.FullName;

        var dbOptions = new DbContextOptionsBuilder<BookingsDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(migrationsAssembly))
            .Options;

        await using (var dbContext = new BookingsDbContext(dbOptions))
        {
            await dbContext.Database.MigrateAsync();
        }

        using var migratorHost = Host.CreateDefaultBuilder()
            .UseWolverine(options => options.PersistMessagesWithPostgresql(connectionString, "wolverine"))
            .Build();

        var messageStore = migratorHost.Services.GetRequiredService<IMessageStore>();

        await messageStore.Admin.MigrateAsync();
    }
}
