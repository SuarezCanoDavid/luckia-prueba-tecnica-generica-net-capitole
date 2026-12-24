using Booking.Application.Bookings.Commands.CancelBooking;
using Booking.Application.Bookings.Commands.ConfirmBooking;

namespace Booking.Application.Tests.Bookings;

public class CancelAndConfirmCommandValidatorTests
{
    [Fact]
    public async Task ConfirmValidator_WithValidBookingId_IsValid()
    {
        var validator = new ConfirmBookingCommandValidator();
        var command = new ConfirmBookingCommand
        {
            BookingId = Guid.CreateVersion7()
        };

        var result = await validator.ValidateAsync(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ConfirmValidator_WithEmptyBookingId_FailsOnBookingId()
    {
        var validator = new ConfirmBookingCommandValidator();
        var command = new ConfirmBookingCommand
        {
            BookingId = Guid.Empty
        };

        var result = await validator.ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ConfirmBookingCommand.BookingId));
    }

    [Fact]
    public async Task CancelValidator_WithEmptyBookingId_FailsOnBookingId()
    {
        var validator = new CancelBookingCommandValidator();
        var command = new CancelBookingCommand
        {
            BookingId = Guid.Empty
        };

        var result = await validator.ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CancelBookingCommand.BookingId));
    }

    [Fact]
    public async Task CancelValidator_WithNullOrMaxLengthReason_IsValid()
    {
        var validator = new CancelBookingCommandValidator();
        var bookingId = Guid.CreateVersion7();

        var nullReasonResult = await validator.ValidateAsync(new CancelBookingCommand
        {
            BookingId = bookingId,
            Reason = null
        });

        var maxReasonResult = await validator.ValidateAsync(new CancelBookingCommand
        {
            BookingId = bookingId,
            Reason = new string('R', 500)
        });

        Assert.True(nullReasonResult.IsValid);
        Assert.True(maxReasonResult.IsValid);
    }

    [Fact]
    public async Task CancelValidator_WithTooLongReason_FailsOnReason()
    {
        var validator = new CancelBookingCommandValidator();
        var command = new CancelBookingCommand
        {
            BookingId = Guid.CreateVersion7(),
            Reason = new string('R', 501)
        };

        var result = await validator.ValidateAsync(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CancelBookingCommand.Reason));
    }
}
