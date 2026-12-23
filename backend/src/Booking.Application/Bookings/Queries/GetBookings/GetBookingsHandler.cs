using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;

namespace Booking.Application.Bookings.Queries.GetBookings;

public sealed class GetBookingsHandler(IBookingQueries bookingQueries)
{
    public const int MaxPageSize = 100;

    public async Task<Result<PagedResult<BookingDto>>> Handle(
        GetBookingsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            return Result.Failure<PagedResult<BookingDto>>(BookingErrors.InvalidPagination);
        }

        if (!BookingSort.TryParse(query.Sort, out var sort))
        {
            return Result.Failure<PagedResult<BookingDto>>(BookingErrors.InvalidSort);
        }

        if (query.From.HasValue && query.To.HasValue && query.From.Value.ToUniversalTime() >= query.To.Value.ToUniversalTime())
        {
            return Result.Failure<PagedResult<BookingDto>>(BookingErrors.InvalidDateRange);
        }

        ResourceId? resourceId = null;

        if (!string.IsNullOrWhiteSpace(query.ResourceId))
        {
            var resourceIdResult = ResourceId.Create(query.ResourceId);

            if (resourceIdResult.IsFailure)
            {
                return Result.Failure<PagedResult<BookingDto>>(resourceIdResult.Error);
            }

            resourceId = resourceIdResult.Value;
        }

        var specification = new BookingFilterSpec(resourceId, query.From, query.To);
        var result = await bookingQueries.GetPagedAsync(specification, sort, query.Page, query.PageSize, cancellationToken);

        return Result.Success(result);
    }
}
