using Booking.Domain.Common;
using Booking.Domain.Events;
using Booking.Domain.ValueObjects;

namespace Booking.Domain.Entities;

public sealed class Booking
{
    private readonly List<IDomainEvent> _domainEvents = [];

    private Booking()
    {
        Id = null!;
        ResourceId = null!;
        Customer = null!;
        Period = null!;
    }

    private Booking(BookingId id, ResourceId resourceId, Customer customer, DateRange period, DateTimeOffset createdAt)
    {
        Id = id;
        ResourceId = resourceId;
        Customer = customer;
        Period = period;
        Status = BookingStatus.Pending;
        CreatedAt = createdAt;
    }

    public BookingId Id { get; }
    public ResourceId ResourceId { get; }
    public Customer Customer { get; }
    public DateRange Period { get; }
    public BookingStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static Result<Booking> Create(ResourceId resourceId, Customer customer, DateRange period, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(resourceId);
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var nowUtc = timeProvider.GetUtcNow();

        if (period.Start <= nowUtc)
        {
            return Result.Failure<Booking>(BookingErrors.StartInPast);
        }

        var booking = new Booking(BookingId.New(), resourceId, customer, period, nowUtc);

        var @event = new BookingCreated
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = nowUtc,
            BookingId = booking.Id,
            ResourceId = booking.ResourceId,
            Period = booking.Period,
            Customer = booking.Customer
        };

        booking.RaiseDomainEvent(@event);

        return Result.Success(booking);
    }

    public Result Confirm(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != BookingStatus.Pending)
        {
            return Result.Failure(BookingErrors.InvalidTransition);
        }

        var nowUtc = timeProvider.GetUtcNow();

        Status = BookingStatus.Confirmed;
        ConfirmedAt = nowUtc;

        var @event = new BookingConfirmed
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = nowUtc,
            BookingId = Id,
            ResourceId = ResourceId,
            Period = Period,
            CustomerEmail = Customer.Email
        };

        RaiseDomainEvent(@event);

        return Result.Success();
    }

    public Result Cancel(string? reason, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status == BookingStatus.Cancelled)
        {
            return Result.Failure(BookingErrors.InvalidTransition);
        }

        var nowUtc = timeProvider.GetUtcNow();

        Status = BookingStatus.Cancelled;
        CancelledAt = nowUtc;
        CancellationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var @event = new BookingCancelled
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = nowUtc,
            BookingId = Id,
            ResourceId = ResourceId,
            Period = Period,
            CustomerEmail = Customer.Email,
            Reason = CancellationReason
        };

        RaiseDomainEvent(@event);

        return Result.Success();
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    private void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
