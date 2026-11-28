using Booking.Domain.Common;
using Booking.Domain.Entities;

namespace Booking.Domain.ValueObjects;

public sealed record BookingId
{
    public Guid Value { get; }

    private BookingId(Guid value) => Value = value;

    public static BookingId New() => new(Guid.CreateVersion7());

    public static Result<BookingId> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Result.Failure<BookingId>(BookingErrors.InvalidBookingId);
        }

        return Result.Success(new BookingId(value));
    }

    public override string ToString() => Value.ToString();
}
