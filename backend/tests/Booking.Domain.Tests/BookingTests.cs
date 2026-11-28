using Booking.Domain.Entities;
using Booking.Domain.Events;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Domain.Tests;

public class BookingTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static (ResourceId ResourceId, Customer Customer, DateRange Period) ValidInputs()
    {
        var resourceId = ResourceId.Create("Room-A").Value;
        var customer = Customer.Create("Alice Smith", "alice@example.com").Value;
        var period = DateRange.Create(BaseNow.AddHours(1), BaseNow.AddHours(2)).Value;
        return (resourceId, customer, period);
    }

    [Fact]
    public void Create_WithFutureStart_CreatesPendingBookingAndRaisesBookingCreated()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();

        var result = BookingEntity.Create(resourceId, customer, period, clock);

        Assert.True(result.IsSuccess);
        var booking = result.Value;
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(BaseNow, booking.CreatedAt);
        Assert.Null(booking.ConfirmedAt);
        Assert.Null(booking.CancelledAt);

        var createdEvent = Assert.Single(booking.DomainEvents);
        var typed = Assert.IsType<BookingCreated>(createdEvent);
        Assert.Equal(booking.Id, typed.BookingId);
        Assert.Equal(resourceId, typed.ResourceId);
        Assert.Equal(BaseNow, typed.OccurredAtUtc);
    }

    [Theory]
    [InlineData(0)]   // Exactly now
    [InlineData(-30)] // In the past
    public void Create_WithStartNotInFuture_ReturnsStartInPast(int minutesOffset)
    {
        var clock = new StubTimeProvider(BaseNow);
        var resourceId = ResourceId.Create("Room-A").Value;
        var customer = Customer.Create("Alice Smith", "alice@example.com").Value;
        var period = DateRange.Create(BaseNow.AddMinutes(minutesOffset), BaseNow.AddHours(2)).Value;

        var result = BookingEntity.Create(resourceId, customer, period, clock);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.StartInPast, result.Error);
    }

    [Fact]
    public void Confirm_FromPending_TransitionsToConfirmedAndRaisesBookingConfirmed()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.ClearDomainEvents();

        clock.Advance(TimeSpan.FromMinutes(10));
        var result = booking.Confirm(clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(BaseNow.AddMinutes(10), booking.ConfirmedAt);

        var confirmedEvent = Assert.IsType<BookingConfirmed>(Assert.Single(booking.DomainEvents));
        Assert.Equal(booking.Id, confirmedEvent.BookingId);
        Assert.Equal(customer.Email, confirmedEvent.CustomerEmail);
    }

    [Fact]
    public void Confirm_FromConfirmed_ReturnsInvalidTransitionAndRaisesNoEvent()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.Confirm(clock);
        booking.ClearDomainEvents();

        var result = booking.Confirm(clock);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidTransition, result.Error);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Empty(booking.DomainEvents);
    }

    [Fact]
    public void Confirm_FromCancelled_ReturnsInvalidTransitionAndRaisesNoEvent()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.Cancel("Changed plans", clock);
        booking.ClearDomainEvents();

        var result = booking.Confirm(clock);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidTransition, result.Error);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Empty(booking.DomainEvents);
    }

    [Fact]
    public void Cancel_FromPending_TransitionsToCancelledWithTrimmedReason()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.ClearDomainEvents();

        clock.Advance(TimeSpan.FromMinutes(5));
        var result = booking.Cancel("  No longer needed  ", clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(BaseNow.AddMinutes(5), booking.CancelledAt);
        Assert.Equal("No longer needed", booking.CancellationReason);

        var cancelledEvent = Assert.IsType<BookingCancelled>(Assert.Single(booking.DomainEvents));
        Assert.Equal("No longer needed", cancelledEvent.Reason);
    }

    [Fact]
    public void Cancel_FromConfirmed_TransitionsToCancelledWithoutReason()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.Confirm(clock);
        booking.ClearDomainEvents();

        var result = booking.Cancel(null, clock);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Null(booking.CancellationReason);
        Assert.IsType<BookingCancelled>(Assert.Single(booking.DomainEvents));
    }

    [Fact]
    public void Cancel_FromCancelled_ReturnsInvalidTransitionAndRaisesNoEvent()
    {
        var clock = new StubTimeProvider(BaseNow);
        var (resourceId, customer, period) = ValidInputs();
        var booking = BookingEntity.Create(resourceId, customer, period, clock).Value;
        booking.Cancel("First cancel", clock);
        booking.ClearDomainEvents();

        var result = booking.Cancel("Second cancel", clock);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidTransition, result.Error);
        Assert.Equal("First cancel", booking.CancellationReason);
        Assert.Empty(booking.DomainEvents);
    }
}
