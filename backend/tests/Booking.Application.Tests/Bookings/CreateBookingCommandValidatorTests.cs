using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Application.Bookings.Dtos;
using Booking.Application.Tests.Fakes;

namespace Booking.Application.Tests.Bookings;

public class CreateBookingCommandValidatorTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static CreateBookingCommandValidator CreateValidator() =>
        new(new StubTimeProvider(BaseNow));

    private static CreateBookingCommand ValidCommand() => new()
    {
        ResourceId = "Room-A",
        CustomerName = "Alice Smith",
        CustomerEmail = "alice@example.com",
        Start = BaseNow.AddHours(1),
        End = BaseNow.AddHours(2)
    };

    [Fact]
    public async Task ValidateAsync_WithValidCommand_IsValid()
    {
        var result = await CreateValidator().ValidateAsync(ValidCommand());

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ValidateAsync_WithBlankResourceId_FailsOnResourceId(string resourceId)
    {
        var command = ValidCommand() with { ResourceId = resourceId };
        var result = await CreateValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateBookingCommand.ResourceId));
    }

    [Fact]
    public async Task ValidateAsync_WithTooLongResourceId_FailsOnResourceId()
    {
        var command = ValidCommand() with { ResourceId = new string('R', 101) };
        var result = await CreateValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateBookingCommand.ResourceId));
    }

    [Fact]
    public async Task ValidateAsync_WithBlankOrTooLongCustomerName_FailsOnCustomerName()
    {
        var validator = CreateValidator();
        var blankResult = await validator.ValidateAsync(ValidCommand() with { CustomerName = "   " });
        var tooLongResult = await validator.ValidateAsync(ValidCommand() with { CustomerName = new string('A', 101) });

        Assert.Contains(blankResult.Errors, error => error.PropertyName == $"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Name)}");
        Assert.Contains(tooLongResult.Errors, error => error.PropertyName == $"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Name)}");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("user@localhost")]
    public async Task ValidateAsync_WithInvalidEmail_FailsOnCustomerEmail(string email)
    {
        var command = ValidCommand() with { CustomerEmail = email };
        var result = await CreateValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == $"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public async Task ValidateAsync_WithStartNotInFuture_FailsOnStart(int minutesOffset)
    {
        var command = ValidCommand() with
        {
            Start = BaseNow.AddMinutes(minutesOffset),
            End = BaseNow.AddHours(2)
        };

        var result = await CreateValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateBookingCommand.Start));
    }

    [Fact]
    public async Task ValidateAsync_WithEndNotAfterStart_FailsOnEnd()
    {
        var command = ValidCommand() with
        {
            Start = BaseNow.AddHours(2),
            End = BaseNow.AddHours(2)
        };

        var result = await CreateValidator().ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateBookingCommand.End));
    }
}
