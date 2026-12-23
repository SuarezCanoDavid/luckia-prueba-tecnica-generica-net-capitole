using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDto>> Handle(
        CancelBookingCommand command,
        CancellationToken cancellationToken = default)
    {
        var bookingIdResult = BookingId.Create(command.BookingId);

        if (bookingIdResult.IsFailure)
        {
            return Result.Failure<BookingDto>(bookingIdResult.Error);
        }

        var booking = await bookingRepository.GetByIdAsync(bookingIdResult.Value, cancellationToken);

        if (booking is null)
        {
            return Result.Failure<BookingDto>(BookingErrors.NotFound);
        }

        var cancelResult = booking.Cancel(command.Reason, timeProvider);

        if (cancelResult.IsFailure)
        {
            return Result.Failure<BookingDto>(cancelResult.Error);
        }

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailure)
        {
            return Result.Failure<BookingDto>(saveResult.Error);
        }

        return Result.Success(BookingDto.FromDomain(booking));
    }
}
