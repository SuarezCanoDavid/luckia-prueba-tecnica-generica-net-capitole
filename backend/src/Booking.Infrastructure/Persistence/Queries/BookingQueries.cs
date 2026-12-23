using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookings;
using Booking.Application.Ports;
using Booking.Domain.Entities;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Infrastructure.Persistence.Queries;

public sealed class BookingQueries(BookingsDbContext dbContext) : IBookingQueries
{
    public async Task<BookingDto?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.Id == id);

        var row = await ProjectRows(query).FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return MapToDto(row);
    }

    public async Task<PagedResult<BookingDto>> GetPagedAsync(
        ISpecification<BookingEntity> specification,
        BookingSort sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var filtered = dbContext.Bookings
            .AsNoTracking()
            .Where(specification.Criteria);

        var totalCount = await filtered.CountAsync(cancellationToken);
        var sorted = ApplySorting(filtered, sort);

        var paged = sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        var rows = await ProjectRows(paged).ToListAsync(cancellationToken);

        return new PagedResult<BookingDto>
        {
            Items = rows.ConvertAll(MapToDto),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private static IOrderedQueryable<BookingEntity> ApplySorting(IQueryable<BookingEntity> query, BookingSort sort) =>
        (sort.Field, sort.Descending) switch
        {
            (BookingSortField.Start, false) => query.OrderBy(booking => booking.Period.Start).ThenBy(booking => booking.Id),
            (BookingSortField.Start, true) => query.OrderByDescending(booking => booking.Period.Start).ThenBy(booking => booking.Id),
            (BookingSortField.End, false) => query.OrderBy(booking => booking.Period.End).ThenBy(booking => booking.Id),
            (BookingSortField.End, true) => query.OrderByDescending(booking => booking.Period.End).ThenBy(booking => booking.Id),
            (BookingSortField.CreatedAt, false) => query.OrderBy(booking => booking.CreatedAt).ThenBy(booking => booking.Id),
            (BookingSortField.CreatedAt, true) => query.OrderByDescending(booking => booking.CreatedAt).ThenBy(booking => booking.Id),
            (BookingSortField.ResourceId, false) => query.OrderBy(booking => booking.ResourceId).ThenBy(booking => booking.Id),
            (BookingSortField.ResourceId, true) => query.OrderByDescending(booking => booking.ResourceId).ThenBy(booking => booking.Id),
            (BookingSortField.Status, false) => query.OrderBy(booking => booking.Status).ThenBy(booking => booking.Id),
            (BookingSortField.Status, true) => query.OrderByDescending(booking => booking.Status).ThenBy(booking => booking.Id),
            _ => query.OrderBy(booking => booking.Period.Start).ThenBy(booking => booking.Id)
        };

    private static IQueryable<BookingRow> ProjectRows(IQueryable<BookingEntity> query) =>
        query.Select(booking => new BookingRow
        {
            Id = booking.Id,
            ResourceId = booking.ResourceId,
            CustomerName = booking.Customer.Name,
            CustomerEmail = booking.Customer.Email,
            Start = booking.Period.Start,
            End = booking.Period.End,
            Status = booking.Status,
            CreatedAt = booking.CreatedAt,
            ConfirmedAt = booking.ConfirmedAt,
            CancelledAt = booking.CancelledAt,
            CancellationReason = booking.CancellationReason
        });

    private static BookingDto MapToDto(BookingRow row) => new()
    {
        Id = row.Id.Value,
        ResourceId = row.ResourceId.Value,
        Customer = new CustomerDto
        {
            Name = row.CustomerName,
            Email = row.CustomerEmail.Value
        },
        Start = row.Start,
        End = row.End,
        Status = row.Status.ToString(),
        CreatedAt = row.CreatedAt,
        ConfirmedAt = row.ConfirmedAt,
        CancelledAt = row.CancelledAt,
        CancellationReason = row.CancellationReason
    };

    private sealed class BookingRow
    {
        public required BookingId Id { get; init; }
        public required ResourceId ResourceId { get; init; }
        public required string CustomerName { get; init; }
        public required Email CustomerEmail { get; init; }
        public required DateTimeOffset Start { get; init; }
        public required DateTimeOffset End { get; init; }
        public required BookingStatus Status { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public DateTimeOffset? ConfirmedAt { get; init; }
        public DateTimeOffset? CancelledAt { get; init; }
        public string? CancellationReason { get; init; }
    }
}
