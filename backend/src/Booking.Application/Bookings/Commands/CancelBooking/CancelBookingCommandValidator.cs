using FluentValidation;

namespace Booking.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(command => command.BookingId)
            .NotEmpty().WithMessage("Booking ID cannot be empty.");

        RuleFor(command => command.Reason)
            .MaximumLength(500).WithMessage("Cancellation reason must be at most 500 characters.")
            .When(command => command.Reason is not null);
    }
}
