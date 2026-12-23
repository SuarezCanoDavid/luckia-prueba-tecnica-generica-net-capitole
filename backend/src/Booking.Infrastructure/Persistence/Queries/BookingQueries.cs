using Booking.Application.Bookings.Dtos;
using Booking.Application.Ports;
using Booking.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Persistence.Queries;

public sealed class BookingQueries(BookingsDbContext dbContext) : IBookingQueries
{
    public async Task<BookingDto?> GetByIdAsync(
        BookingId id,
        CancellationToken cancellationToken = default)
    {
        var row = await dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.Id == id)
            .Select(booking => new
            {
                booking.Id,
                booking.ResourceId,
                CustomerName = booking.Customer.Name,
                CustomerEmail = booking.Customer.Email,
                booking.Period.Start,
                booking.Period.End,
                booking.Status,
                booking.CreatedAt,
                booking.ConfirmedAt,
                booking.CancelledAt,
                booking.CancellationReason
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new BookingDto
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
    }
}
