using Booking.Application.Bookings.Dtos;
using Booking.Domain.ValueObjects;
using FluentValidation;

namespace Booking.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.ResourceId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Resource ID is required.")
            .MaximumLength(100).WithMessage("Resource ID must be at most 100 characters.");

        RuleFor(command => command.CustomerName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Customer name is required.")
            .MaximumLength(Customer.MaxNameLength).WithMessage($"Customer name must be at most {Customer.MaxNameLength} characters.")
            .OverridePropertyName($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Name)}");

        RuleFor(command => command.CustomerEmail)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Customer email is required.")
            .Must(email => Email.Create(email).IsSuccess).WithMessage("Customer email must have a valid format.")
            .OverridePropertyName($"{nameof(BookingDto.Customer)}.{nameof(CustomerDto.Email)}");

        RuleFor(command => command.Start)
            .Must(start => start.ToUniversalTime() > timeProvider.GetUtcNow())
            .WithMessage("Booking start must be in the future.");

        RuleFor(command => command.End)
            .Must((command, end) => end.ToUniversalTime() > command.Start.ToUniversalTime())
            .WithMessage("Booking end must be strictly after start.");
    }
}
