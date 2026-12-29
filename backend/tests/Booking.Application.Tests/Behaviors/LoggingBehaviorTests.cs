using Booking.Application.Behaviors;
using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Booking.Application.Tests.Behaviors;

public class LoggingBehaviorTests
{
    [Fact]
    public void LogStarted_LogsMessageNameAtInformationLevel()
    {
        var logger = new FakeLogger<LoggingBehavior<CreateBookingCommand>>();
        var behavior = new LoggingBehavior<CreateBookingCommand>(logger);

        behavior.LogStarted();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains(nameof(CreateBookingCommand), entry.Message);
    }

    [Fact]
    public void LogCompleted_WithSuccessResult_LogsMessageNameAtInformationLevel()
    {
        var logger = new FakeLogger<LoggingBehavior<CreateBookingCommand>>();
        var behavior = new LoggingBehavior<CreateBookingCommand>(logger);
        var startTimestamp = behavior.LogStarted();

        behavior.LogCompleted(startTimestamp, Result.Success());

        Assert.Equal(2, logger.Entries.Count);
        var completion = logger.Entries[1];
        Assert.Equal(LogLevel.Information, completion.Level);
        Assert.Contains(nameof(CreateBookingCommand), completion.Message);
    }

    [Fact]
    public void LogCompleted_WithFailureResult_LogsErrorCodeAtWarningLevel()
    {
        var logger = new FakeLogger<LoggingBehavior<CreateBookingCommand>>();
        var behavior = new LoggingBehavior<CreateBookingCommand>(logger);
        var startTimestamp = behavior.LogStarted();
        var error = BookingErrors.Overlap;

        behavior.LogCompleted(startTimestamp, Result.Failure(error));

        Assert.Equal(2, logger.Entries.Count);
        var completion = logger.Entries[1];
        Assert.Equal(LogLevel.Warning, completion.Level);
        Assert.Contains(nameof(CreateBookingCommand), completion.Message);
        Assert.Contains(error.Code, completion.Message);
    }

    [Fact]
    public void LogCompleted_WithNullResult_LogsMessageNameAtInformationLevel()
    {
        var logger = new FakeLogger<LoggingBehavior<CreateBookingCommand>>();
        var behavior = new LoggingBehavior<CreateBookingCommand>(logger);
        var startTimestamp = behavior.LogStarted();

        behavior.LogCompleted(startTimestamp, null);

        Assert.Equal(2, logger.Entries.Count);
        var completion = logger.Entries[1];
        Assert.Equal(LogLevel.Information, completion.Level);
        Assert.Contains(nameof(CreateBookingCommand), completion.Message);
    }

    private sealed record LogEntry(LogLevel Level, string Message);

    private sealed class FakeLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }
}
