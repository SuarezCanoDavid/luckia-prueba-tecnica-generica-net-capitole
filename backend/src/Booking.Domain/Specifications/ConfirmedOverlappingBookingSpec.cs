using System.Linq.Expressions;
using Booking.Domain.Entities;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Domain.Specifications;

/// <summary>
/// Specification matching <see cref="BookingStatus.Confirmed"/> bookings for the same
/// <see cref="ValueObjects.ResourceId"/> whose half-open period <c>[Start, End)</c> overlaps
/// the target <see cref="DateRange"/>, optionally excluding a specific booking by ID.
/// Designed to translate directly to SQL in EF Core.
/// </summary>
public sealed class ConfirmedOverlappingBookingSpec : ISpecification<BookingEntity>
{
    public ResourceId ResourceId { get; }
    public DateRange Period { get; }
    public BookingId? ExcludeId { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="ConfirmedOverlappingBookingSpec"/>.
    /// </summary>
    /// <param name="resourceId">The resource to check for overlapping confirmed bookings.</param>
    /// <param name="period">The candidate half-open time interval <c>[Start, End)</c>.</param>
    /// <param name="excludeId">Optional booking identifier to exclude from the check (e.g., the booking being confirmed).</param>
    public ConfirmedOverlappingBookingSpec(ResourceId resourceId, DateRange period, BookingId? excludeId = null)
    {
        ArgumentNullException.ThrowIfNull(resourceId);
        ArgumentNullException.ThrowIfNull(period);

        ResourceId = resourceId;
        Period = period;
        ExcludeId = excludeId;
    }

    /// <inheritdoc />
    public Expression<Func<BookingEntity, bool>> Criteria
        => ExcludeId is null
            ? booking => booking.ResourceId == ResourceId
                   && booking.Status == BookingStatus.Confirmed
                   && booking.Period.Start < Period.End
                   && Period.Start < booking.Period.End
            : booking => booking.ResourceId == ResourceId
                   && booking.Status == BookingStatus.Confirmed
                   && booking.Period.Start < Period.End
                   && Period.Start < booking.Period.End
                   && booking.Id != ExcludeId;
}
