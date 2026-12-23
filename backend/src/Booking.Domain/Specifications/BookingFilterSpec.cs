using System.Linq.Expressions;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Domain.Specifications;

/// <summary>
/// Specification filtering bookings by optional <see cref="ValueObjects.ResourceId"/> and/or
/// intersecting half-open time interval <c>[from, to)</c>.
/// Designed to translate directly to clean SQL in EF Core containing only active predicates.
/// </summary>
public sealed class BookingFilterSpec : ISpecification<BookingEntity>
{
    public ResourceId? ResourceId { get; }
    public DateTimeOffset? FromUtc { get; }
    public DateTimeOffset? ToUtc { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="BookingFilterSpec"/>.
    /// </summary>
    /// <param name="resourceId">Optional resource identifier to filter by.</param>
    /// <param name="from">Optional inclusive lower bound of the query interval (normalized to UTC).</param>
    /// <param name="to">Optional exclusive upper bound of the query interval (normalized to UTC).</param>
    public BookingFilterSpec(ResourceId? resourceId = null, DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        ResourceId = resourceId;
        FromUtc = from?.ToUniversalTime();
        ToUtc = to?.ToUniversalTime();
    }

    /// <inheritdoc />
    public Expression<Func<BookingEntity, bool>> Criteria => (ResourceId, FromUtc, ToUtc) switch
    {
        (null, null, null) =>
            _ => true,
        (not null, null, null) =>
            booking => booking.ResourceId == ResourceId,
        (null, not null, null) =>
            booking => booking.Period.End > FromUtc.Value,
        (null, null, not null) =>
            booking => booking.Period.Start < ToUtc.Value,
        (not null, not null, null) =>
            booking => booking.ResourceId == ResourceId && booking.Period.End > FromUtc.Value,
        (not null, null, not null) =>
            booking => booking.ResourceId == ResourceId && booking.Period.Start < ToUtc.Value,
        (null, not null, not null) =>
            booking => booking.Period.End > FromUtc.Value && booking.Period.Start < ToUtc.Value,
        (not null, not null, not null) =>
            booking => booking.ResourceId == ResourceId && booking.Period.End > FromUtc.Value && booking.Period.Start < ToUtc.Value
    };
}
