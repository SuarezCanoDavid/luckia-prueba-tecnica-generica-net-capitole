using System.Net.Mime;
using Booking.Infrastructure.Health;
using Booking.Infrastructure.Messaging;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Booking.Api.Extensions;

public static class HealthEndpointExtensions
{
    public static IServiceCollection AddBookingHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        var rabbitOptions = configuration
            .GetSection(RabbitMqOptions.SectionName)
            .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres")
            .AddCheck("rabbitmq", new RabbitMqHealthCheck(rabbitOptions));

        return services;
    }

    public static IEndpointRouteBuilder MapBookingHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteJsonResponseAsync
        });

        return endpoints;
    }

    private static Task WriteJsonResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = MediaTypeNames.Application.Json;

        var checks = report.Entries.ToDictionary(
            entry => entry.Key,
            entry => new
            {
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description
            });

        var payload = new
        {
            status = report.Status.ToString(),
            checks
        };

        return context.Response.WriteAsJsonAsync(payload, context.RequestAborted);
    }
}
