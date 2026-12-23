using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Bookings.Commands.ConfirmBooking;

public sealed class ConfirmBookingHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDto>> Handle(
        ConfirmBookingCommand command,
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

        if (booking.Status != BookingStatus.Pending)
        {
            return Result.Failure<BookingDto>(BookingErrors.InvalidTransition);
        }

        var overlapSpec = new ConfirmedOverlappingBookingSpec(booking.ResourceId, booking.Period, excludeId: booking.Id);

        var hasOverlap = await bookingRepository.AnyAsync(overlapSpec, cancellationToken);

        if (hasOverlap)
        {
            return Result.Failure<BookingDto>(BookingErrors.Overlap);
        }

        var confirmResult = booking.Confirm(timeProvider);

        if (confirmResult.IsFailure)
        {
            return Result.Failure<BookingDto>(confirmResult.Error);
        }

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (saveResult.IsFailure)
        {
            return Result.Failure<BookingDto>(saveResult.Error);
        }

        return Result.Success(BookingDto.FromDomain(booking));
    }
}
