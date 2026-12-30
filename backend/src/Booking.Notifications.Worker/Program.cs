using Booking.Notifications.Worker.Options;
using Booking.Notifications.Worker.Persistence;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.Core;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BookingsDb")
    ?? throw new InvalidOperationException("Connection string 'BookingsDb' is not configured.");

var rabbitOptions = builder.Configuration
    .GetSection(RabbitMqOptions.SectionName)
    .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services.AddDbContext<NotificationsDbContext>(
    options => options.UseNpgsql(
        connectionString,
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.SchemaName)),
    optionsLifetime: ServiceLifetime.Singleton);

builder.Services.AddScoped<NotificationStore>();

builder.Logging.AddOpenTelemetry(logging =>
{
    logging.IncludeFormattedMessage = true;
    logging.IncludeScopes = true;
});

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource("Wolverine"));

var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Services.AddOpenTelemetry().UseOtlpExporter();
}

builder.UseWolverine(options =>
{
    options.CodeGeneration.TypeLoadMode = TypeLoadMode.Auto;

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
    });

    options.ListenToRabbitQueue("booking.notifications")
        .DeadLetterQueueing(new DeadLetterQueue("booking.notifications.dlq"));

    options.Policies.OnAnyException()
        .RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds())
        .Then.MoveToErrorQueue();
});

var host = builder.Build();
return await host.RunJasperFxCommands(args);
