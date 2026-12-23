using Booking.Application.Bookings.Commands.CancelBooking;
using Booking.Application.Bookings.Commands.ConfirmBooking;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Entities;
using Booking.Domain.Events;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Bookings;

public class CancelBookingHandlerTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static BookingEntity CreateBooking(
        string resourceId,
        int startHour, int startMinute,
        int endHour, int endMinute,
        BookingStatus targetStatus = BookingStatus.Pending)
    {
        var clock = new StubTimeProvider(BaseNow);
        var resource = ResourceId.Create(resourceId).Value;
        var customer = Customer.Create("Alice Smith", "alice@example.com").Value;
        var period = DateRange.Create(
            new DateTimeOffset(2026, 12, 1, startHour, startMinute, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, endHour, endMinute, 0, TimeSpan.Zero)).Value;

        var booking = BookingEntity.Create(resource, customer, period, clock).Value;

        if (targetStatus == BookingStatus.Confirmed)
        {
            booking.Confirm(clock);
        }
        else if (targetStatus == BookingStatus.Cancelled)
        {
            booking.Cancel("Initial reason", clock);
        }

        booking.ClearDomainEvents();

        return booking;
    }

    [Fact]
    public async Task Handle_PendingBookingWithReason_CancelsPersistsAndReturnsDto()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0);

        await repository.AddAsync(booking);
        clock.Advance(TimeSpan.FromMinutes(20));

        var handler = new CancelBookingHandler(repository, unitOfWork, clock);
        var command = new CancelBookingCommand
        {
            BookingId = booking.Id.Value,
            Reason = "  Meeting rescheduled  "
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(booking.Id.Value, result.Value.Id);
        Assert.Equal(nameof(BookingStatus.Cancelled), result.Value.Status);
        Assert.Equal("Meeting rescheduled", result.Value.CancellationReason);
        Assert.Equal(BaseNow.AddMinutes(20), result.Value.CancelledAt);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ConfirmedBookingWithoutReason_CancelsWithNullReasonAndPersists()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);

        await repository.AddAsync(booking);
        clock.Advance(TimeSpan.FromMinutes(30));

        var handler = new CancelBookingHandler(repository, unitOfWork, clock);
        var command = new CancelBookingCommand
        {
            BookingId = booking.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(nameof(BookingStatus.Cancelled), result.Value.Status);
        Assert.Null(result.Value.CancellationReason);
        Assert.Equal(BaseNow.AddMinutes(30), result.Value.CancelledAt);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_AlreadyCancelledBooking_ReturnsInvalidTransitionWithoutSaving()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Cancelled);

        await repository.AddAsync(booking);

        var handler = new CancelBookingHandler(repository, unitOfWork, clock);
        var command = new CancelBookingCommand
        {
            BookingId = booking.Id.Value,
            Reason = "Duplicate cancel"
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidTransition, result.Error);
        Assert.Equal("Initial reason", booking.CancellationReason);
        Assert.DoesNotContain(booking.DomainEvents, e => e is BookingCancelled);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ReturnsNotFoundWithoutSaving()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var handler = new CancelBookingHandler(repository, unitOfWork, clock);
        var command = new CancelBookingCommand
        {
            BookingId = Guid.CreateVersion7()
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.NotFound, result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithEmptyBookingId_ReturnsInvalidBookingIdWithoutSaving()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var handler = new CancelBookingHandler(repository, unitOfWork, clock);
        var command = new CancelBookingCommand
        {
            BookingId = Guid.Empty
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidBookingId, result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_CancellingConfirmedBooking_AllowsConfirmingPreviouslyOverlappingBooking()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var first = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var second = CreateBooking("Room-A", 10, 30, 11, 30);

        await repository.AddAsync(first);
        await repository.AddAsync(second);

        var cancelHandler = new CancelBookingHandler(repository, unitOfWork, clock);
        var confirmHandler = new ConfirmBookingHandler(repository, unitOfWork, clock);

        var cancelResult = await cancelHandler.Handle(new CancelBookingCommand
        {
            BookingId = first.Id.Value,
            Reason = "Released slot"
        });

        Assert.True(cancelResult.IsSuccess);

        var confirmResult = await confirmHandler.Handle(new ConfirmBookingCommand
        {
            BookingId = second.Id.Value
        });

        Assert.True(confirmResult.IsSuccess);
        Assert.Equal(nameof(BookingStatus.Confirmed), confirmResult.Value.Status);
    }
}
