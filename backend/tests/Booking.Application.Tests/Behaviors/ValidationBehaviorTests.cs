using Booking.Application.Behaviors;
using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Application.Bookings.Dtos;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Common;
using FluentValidation;

namespace Booking.Application.Tests.Behaviors;

public class ValidationBehaviorTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidateAsync_WithValidCommand_ReturnsNull()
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

        var error = await behavior.ValidateAsync(command);

        Assert.Null(error);
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidCommand_ReturnsValidationDomainErrorWithAllFieldErrors()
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

        var error = await behavior.ValidateAsync(command);

        var validationError = Assert.IsType<ValidationDomainError>(error);
        Assert.Equal("booking.validation_error", validationError.Code);
        Assert.Equal(DomainErrorType.Validation, validationError.Type);

        Assert.Contains(nameof(CreateBookingCommand.ResourceId), validationError.Errors.Keys);
        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Name)}", validationError.Errors.Keys);
        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}", validationError.Errors.Keys);
        Assert.Contains(nameof(CreateBookingCommand.Start), validationError.Errors.Keys);
        Assert.Contains(nameof(CreateBookingCommand.End), validationError.Errors.Keys);
    }

    [Fact]
    public async Task ValidateAsync_WithNoValidators_ReturnsNull()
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

        var error = await behavior.ValidateAsync(command);

        Assert.Null(error);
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

        var error = await behavior.ValidateAsync(command);

        var validationError = Assert.IsType<ValidationDomainError>(error);
        Assert.Contains($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}", validationError.Errors.Keys);
        Assert.Contains(nameof(CreateBookingCommand.ResourceId), validationError.Errors.Keys);
    }
}
