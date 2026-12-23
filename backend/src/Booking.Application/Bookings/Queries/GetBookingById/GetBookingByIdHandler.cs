using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Bookings.Queries.GetBookingById;

public sealed class GetBookingByIdHandler(IBookingQueries bookingQueries)
{
    public async Task<Result<BookingDto>> Handle(
        GetBookingByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var bookingIdResult = BookingId.Create(query.BookingId);

        if (bookingIdResult.IsFailure)
        {
            return Result.Failure<BookingDto>(bookingIdResult.Error);
        }

        var booking = await bookingQueries.GetByIdAsync(bookingIdResult.Value, cancellationToken);

        if (booking is null)
        {
            return Result.Failure<BookingDto>(BookingErrors.NotFound);
        }

        return Result.Success(booking);
    }
}
