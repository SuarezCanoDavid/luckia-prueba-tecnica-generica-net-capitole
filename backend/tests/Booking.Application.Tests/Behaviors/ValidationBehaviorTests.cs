using Booking.Application.Behaviors;
using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Application.Bookings.Dtos;
using Booking.Application.Tests.Fakes;
using FluentValidation;

namespace Booking.Application.Tests.Behaviors;

public class ValidationBehaviorTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidateAsync_WithValidCommand_DoesNotThrow()
    {
        var validator = new CreateBookingCommandValidator(new StubTimeProvider(BaseNow));
        var behavior = new ValidationBehavior<CreateBookingCommand>([validator]);
        var command = new CreateBookingCommand
        {
            ResourceId = "Room-A",
            CustomerName = "Alice Smith",
            CustomerEmail = "alice@example.com",
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2)
        };

        var exception = await Record.ExceptionAsync(() => behavior.ValidateAsync(command));

        Assert.Null(exception);
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidCommand_ThrowsValidationExceptionWithAllFieldErrors()
    {
        var validator = new CreateBookingCommandValidator(new StubTimeProvider(BaseNow));
        var behavior = new ValidationBehavior<CreateBookingCommand>([validator]);
        var command = new CreateBookingCommand
        {
            ResourceId = "   ",
            CustomerName = string.Empty,
            CustomerEmail = "not-an-email",
            Start = BaseNow.AddHours(-1),
            End = BaseNow.AddHours(-2)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => behavior.ValidateAsync(command));

        var propertyNames = exception.Errors
            .Select(error => error.PropertyName)
            .ToHashSet();

        Assert.Contains(nameof(CreateBookingCommand.ResourceId), propertyNames);
        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Name)}", propertyNames);
        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}", propertyNames);
        Assert.Contains(nameof(CreateBookingCommand.Start), propertyNames);
        Assert.Contains(nameof(CreateBookingCommand.End), propertyNames);
    }

    [Fact]
    public async Task ValidateAsync_WithNoValidators_DoesNotThrow()
    {
        var behavior = new ValidationBehavior<CreateBookingCommand>([]);
        var command = new CreateBookingCommand
        {
            ResourceId = string.Empty,
            CustomerName = string.Empty,
            CustomerEmail = "invalid",
            Start = BaseNow.AddHours(-1),
            End = BaseNow.AddHours(-2)
        };

        var exception = await Record.ExceptionAsync(() => behavior.ValidateAsync(command));

        Assert.Null(exception);
    }

    [Fact]
    public async Task ValidateAsync_WithMultipleValidators_AggregatesFailuresFromAllValidators()
    {
        var timeProvider = new StubTimeProvider(BaseNow);
        var primaryValidator = new CreateBookingCommandValidator(timeProvider);
        var extraValidator = new InlineValidator<CreateBookingCommand>();

        extraValidator.RuleFor(command => command.ResourceId)
            .Must(id => !id.StartsWith("FORBIDDEN-", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Resource is forbidden.");

        var behavior = new ValidationBehavior<CreateBookingCommand>([primaryValidator, extraValidator]);
        var command = new CreateBookingCommand
        {
            ResourceId = "FORBIDDEN-Room",
            CustomerName = "Alice Smith",
            CustomerEmail = "bad-email",
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => behavior.ValidateAsync(command));

        var propertyNames = exception.Errors
            .Select(error => error.PropertyName)
            .ToHashSet();

        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}", propertyNames);
        Assert.Contains(nameof(CreateBookingCommand.ResourceId), propertyNames);
    }
}
