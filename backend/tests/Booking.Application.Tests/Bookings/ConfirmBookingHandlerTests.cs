using Booking.Application.Bookings.Commands.ConfirmBooking;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Common;
using Booking.Domain.Entities;
using Booking.Domain.Events;
using Booking.Domain.ValueObjects;
using BookingEntity = Booking.Domain.Entities.Booking;

namespace Booking.Application.Tests.Bookings;

public class ConfirmBookingHandlerTests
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
            booking.Cancel("Cancelled in test", clock);
        }

        booking.ClearDomainEvents();

        return booking;
    }

    [Fact]
    public async Task Handle_WithoutOverlap_ConfirmsBookingPersistsAndReturnsDto()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0);

        await repository.AddAsync(booking);
        clock.Advance(TimeSpan.FromMinutes(15));

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = booking.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(booking.Id.Value, result.Value.Id);
        Assert.Equal(nameof(BookingStatus.Confirmed), result.Value.Status);
        Assert.Equal(BaseNow.AddMinutes(15), result.Value.ConfirmedAt);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithOverlappingConfirmedBookingOnSameResource_ReturnsOverlapWithoutMutatingOrSaving()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var existingConfirmed = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var candidate = CreateBooking("Room-A", 10, 30, 11, 30);

        await repository.AddAsync(existingConfirmed);
        await repository.AddAsync(candidate);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = candidate.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.Overlap, result.Error);
        Assert.Equal(BookingStatus.Pending, candidate.Status);
        Assert.Null(candidate.ConfirmedAt);
        Assert.DoesNotContain(candidate.DomainEvents, e => e is BookingConfirmed);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithAdjacentConfirmedBookingOnSameResource_ConfirmsSuccessfully()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var existingConfirmed = CreateBooking("Room-A", 10, 0, 11, 0, BookingStatus.Confirmed);
        var adjacent = CreateBooking("Room-A", 11, 0, 12, 0);

        await repository.AddAsync(existingConfirmed);
        await repository.AddAsync(adjacent);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = adjacent.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(nameof(BookingStatus.Confirmed), result.Value.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithOverlappingConfirmedBookingOnDifferentResource_ConfirmsSuccessfully()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var otherResourceConfirmed = CreateBooking("Room-B", 10, 0, 11, 0, BookingStatus.Confirmed);
        var candidate = CreateBooking("Room-A", 10, 0, 11, 0);

        await repository.AddAsync(otherResourceConfirmed);
        await repository.AddAsync(candidate);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = candidate.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(nameof(BookingStatus.Confirmed), result.Value.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithOverlappingPendingBookingOnSameResource_ConfirmsSuccessfully()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var otherPending = CreateBooking("Room-A", 10, 0, 11, 0);
        var candidate = CreateBooking("Room-A", 10, 30, 11, 30);

        await repository.AddAsync(otherPending);
        await repository.AddAsync(candidate);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = candidate.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal(nameof(BookingStatus.Confirmed), result.Value.Status);
        Assert.Equal(BookingStatus.Pending, otherPending.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenBookingDoesNotExist_ReturnsNotFoundWithoutSaving()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = Guid.CreateVersion7()
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.NotFound, result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Cancelled)]
    public async Task Handle_WhenBookingIsAlreadyConfirmedOrCancelled_ReturnsInvalidTransitionWithoutSaving(
        BookingStatus initialStatus)
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0, initialStatus);

        await repository.AddAsync(booking);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = booking.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidTransition, result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WhenUnitOfWorkReturnsOverlap_PropagatesOverlapError()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork
        {
            NextResult = Result.Failure(BookingErrors.Overlap)
        };
        var clock = new StubTimeProvider(BaseNow);
        var booking = CreateBooking("Room-A", 10, 0, 11, 0);

        await repository.AddAsync(booking);

        var handler = new ConfirmBookingHandler(repository, unitOfWork, clock);
        var command = new ConfirmBookingCommand
        {
            BookingId = booking.Id.Value
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.Overlap, result.Error);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
}
