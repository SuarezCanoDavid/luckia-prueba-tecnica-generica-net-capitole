using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookings;
using Booking.Application.Ports;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Fakes;

internal sealed class InMemoryBookingQueries : IBookingQueries
{
    private readonly List<BookingEntity> _bookings = [];

    public void Add(BookingEntity booking) => _bookings.Add(booking);

    public Task<BookingDto?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default)
    {
        var booking = _bookings.FirstOrDefault(b => b.Id == id);

        return Task.FromResult(booking is null ? null : BookingDto.FromDomain(booking));
    }

    public Task<PagedResult<BookingDto>> GetPagedAsync(
        ISpecification<BookingEntity> specification,
        BookingSort sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var filtered = _bookings
            .Where(specification.Criteria.Compile())
            .ToList();

        var totalCount = filtered.Count;
        var sorted = ApplySorting(filtered, sort);

        var items = sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(BookingDto.FromDomain)
            .ToList();

        return Task.FromResult(new PagedResult<BookingDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    private static IOrderedEnumerable<BookingEntity> ApplySorting(
        IEnumerable<BookingEntity> source,
        BookingSort sort) => (sort.Field, sort.Descending) switch
    {
        (BookingSortField.Start, false) => source.OrderBy(b => b.Period.Start).ThenBy(b => b.Id.Value),
        (BookingSortField.Start, true) => source.OrderByDescending(b => b.Period.Start).ThenBy(b => b.Id.Value),
        (BookingSortField.End, false) => source.OrderBy(b => b.Period.End).ThenBy(b => b.Id.Value),
        (BookingSortField.End, true) => source.OrderByDescending(b => b.Period.End).ThenBy(b => b.Id.Value),
        (BookingSortField.CreatedAt, false) => source.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id.Value),
        (BookingSortField.CreatedAt, true) => source.OrderByDescending(b => b.CreatedAt).ThenBy(b => b.Id.Value),
        (BookingSortField.ResourceId, false) => source.OrderBy(b => b.ResourceId.Value).ThenBy(b => b.Id.Value),
        (BookingSortField.ResourceId, true) => source.OrderByDescending(b => b.ResourceId.Value).ThenBy(b => b.Id.Value),
        (BookingSortField.Status, false) => source.OrderBy(b => b.Status).ThenBy(b => b.Id.Value),
        (BookingSortField.Status, true) => source.OrderByDescending(b => b.Status).ThenBy(b => b.Id.Value),
        _ => source.OrderBy(b => b.Period.Start).ThenBy(b => b.Id.Value)
    };
}
