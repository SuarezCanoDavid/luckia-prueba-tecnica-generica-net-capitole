using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Contracts.Events;
using Booking.Infrastructure.Messaging;
using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;
using Wolverine.RabbitMQ.Internal;

namespace Booking.Infrastructure.Extensions;

public static class WolverineExtensions
{
    public static IHostBuilder UseBookingWolverine(this IHostBuilder host, IConfiguration configuration) =>
        host.UseWolverine(options =>
        {
            var connectionString = configuration.GetConnectionString("BookingsDb")
                ?? throw new InvalidOperationException("Connection string 'BookingsDb' is not configured.");

            var rabbitOptions = configuration
                .GetSection(RabbitMqOptions.SectionName)
                .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

            var typeLoadMode = configuration.GetValue<TypeLoadMode?>("Wolverine:TypeLoadMode") ?? TypeLoadMode.Auto;

            options.Discovery.IncludeAssembly(typeof(CreateBookingCommand).Assembly);
            options.Policies.Add<LoggingBehaviorPolicy>();
            options.Policies.Add<ValidationBehaviorPolicy>();
            options.CodeGeneration.TypeLoadMode = typeLoadMode;

            // Keep all DDL in Booking.Migrator; API never modifies database schema at startup.
            options.AutoBuildMessageStorageOnStartup = AutoCreate.None;
            options.PersistMessagesWithPostgresql(connectionString, "wolverine");
            options.UseEntityFrameworkCoreTransactions();

            options.UseRabbitMq(rabbit =>
            {
                rabbit.HostName = rabbitOptions.Host;
                rabbit.Port = rabbitOptions.Port;
                rabbit.UserName = rabbitOptions.Username;
                rabbit.Password = rabbitOptions.Password;
            })
            .AutoProvision()
            .DeclareExchange("booking.events", exchange =>
            {
                exchange.ExchangeType = ExchangeType.Topic;
                exchange.BindQueue("booking.notifications", "booking.confirmed.v1");
                exchange.BindQueue("booking.notifications", "booking.cancelled.v1");
            })
            .DeclareQueue("booking.notifications", queue =>
            {
                if (queue is RabbitMqQueue mq)
                {
                    mq.DeadLetterQueue = new DeadLetterQueue("booking.notifications.dlq");
                }
            });

            options.PublishMessage<BookingConfirmedV1>()
                .ToRabbitRoutingKey("booking.events", "booking.confirmed.v1")
                .UseDurableOutbox();

            options.PublishMessage<BookingCancelledV1>()
                .ToRabbitRoutingKey("booking.events", "booking.cancelled.v1")
                .UseDurableOutbox();
        });
}
