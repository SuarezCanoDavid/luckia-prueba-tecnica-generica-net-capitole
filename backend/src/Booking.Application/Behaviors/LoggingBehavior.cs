using System.Diagnostics;
using Booking.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Booking.Application.Behaviors;

public sealed class LoggingBehavior<TMessage>(ILogger<LoggingBehavior<TMessage>> logger)
{
    public long LogStarted()
    {
        logger.LogInformation("Handling {MessageName}", typeof(TMessage).Name);

        return Stopwatch.GetTimestamp();
    }

    public void LogCompleted(long startTimestamp, Result? result)
    {
        var elapsed = Stopwatch.GetElapsedTime(startTimestamp);

        if (result is { IsFailure: true })
        {
            logger.LogWarning(
                "Handled {MessageName} with failure {ErrorCode} in {ElapsedMs:F1}ms",
                typeof(TMessage).Name,
                result.Error.Code,
                elapsed.TotalMilliseconds);

            return;
        }

        logger.LogInformation(
            "Handled {MessageName} in {ElapsedMs:F1}ms",
            typeof(TMessage).Name,
            elapsed.TotalMilliseconds);
    }
}
