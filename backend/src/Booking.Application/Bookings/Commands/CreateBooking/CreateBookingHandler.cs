using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Bookings.Commands.CreateBooking;

public sealed class CreateBookingHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDto>> Handle(CreateBookingCommand command, CancellationToken cancellationToken = default)
    {
        var resourceIdResult = ResourceId.Create(command.ResourceId);

        if (resourceIdResult.IsFailure)
        {
            return Result.Failure<BookingDto>(resourceIdResult.Error);
        }

        var customerResult = Customer.Create(command.CustomerName, command.CustomerEmail);

        if (customerResult.IsFailure)
        {
            return Result.Failure<BookingDto>(customerResult.Error);
        }

        var periodResult = DateRange.Create(command.Start, command.End);

        if (periodResult.IsFailure)
        {
            return Result.Failure<BookingDto>(periodResult.Error);
        }

        var bookingResult = BookingEntity.Create(resourceIdResult.Value, customerResult.Value, periodResult.Value, timeProvider);

        if (bookingResult.IsFailure)
        {
            return Result.Failure<BookingDto>(bookingResult.Error);
        }

        await bookingRepository.AddAsync(bookingResult.Value, cancellationToken);

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailure)
        {
            return Result.Failure<BookingDto>(saveResult.Error);
        }

        return Result.Success(BookingDto.FromDomain(bookingResult.Value));
    }
}

