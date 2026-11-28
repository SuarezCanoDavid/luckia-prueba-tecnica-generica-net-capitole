using Booking.Application.Ports;
using Booking.Domain.Specifications;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Fakes;

internal sealed class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<BookingEntity> _bookings = [];

    public IReadOnlyList<BookingEntity> Bookings => _bookings;

    public Task<BookingEntity?> GetByIdAsync(BookingId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_bookings.FirstOrDefault(booking => booking.Id == id));

    public Task AddAsync(BookingEntity booking, CancellationToken cancellationToken = default)
    {
        _bookings.Add(booking);
        return Task.CompletedTask;
    }

    public Task<bool> AnyAsync(ISpecification<BookingEntity> specification, CancellationToken cancellationToken = default)
    {
        var predicate = specification.Criteria.Compile();
        return Task.FromResult(_bookings.Any(predicate));
    }
}
