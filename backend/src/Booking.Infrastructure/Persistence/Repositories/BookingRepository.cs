using Booking.Application.Ports;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Infrastructure.Persistence.Repositories;

public sealed class BookingRepository(BookingsDbContext dbContext) : IBookingRepository
{
    public Task<BookingEntity?> GetByIdAsync(BookingId id, CancellationToken cancellationToken = default) =>
        dbContext.Bookings.FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);

    public async Task AddAsync(BookingEntity booking, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings.AddAsync(booking, cancellationToken);

    public Task<bool> AnyAsync(ISpecification<BookingEntity> specification, CancellationToken cancellationToken = default) =>
        dbContext.Bookings.AnyAsync(specification.Criteria, cancellationToken);
}
