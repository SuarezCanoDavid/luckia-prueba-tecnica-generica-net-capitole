using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Application.Tests.Fakes;
using Booking.Domain.Entities;

namespace Booking.Application.Tests.Bookings;

public class CreateBookingHandlerTests
{
    private static readonly DateTimeOffset BaseNow = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_WithValidCommand_CreatesPendingBookingPersistsAndReturnsDto()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var clock = new StubTimeProvider(BaseNow);
        var handler = new CreateBookingHandler(repository, unitOfWork, clock);

        var command = new CreateBookingCommand
        {
            ResourceId = "Room-A",
            CustomerName = "Alice Smith",
            CustomerEmail = "Alice@Example.com",
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2)
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Equal("Room-A", result.Value.ResourceId);
        Assert.Equal("Alice Smith", result.Value.Customer.Name);
        Assert.Equal("alice@example.com", result.Value.Customer.Email);
        Assert.Equal(nameof(BookingStatus.Pending), result.Value.Status);
        Assert.Equal(BaseNow, result.Value.CreatedAt);
        Assert.Null(result.Value.ConfirmedAt);
        Assert.Null(result.Value.CancelledAt);

        var stored = Assert.Single(repository.Bookings);
        Assert.Equal(result.Value.Id, stored.Id.Value);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithBlankResourceId_FailsWithoutPersisting()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateBookingHandler(repository, unitOfWork, new StubTimeProvider(BaseNow));

        var command = new CreateBookingCommand
        {
            ResourceId = "  ",
            CustomerName = "Alice Smith",
            CustomerEmail = "alice@example.com",
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2)
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidResourceId, result.Error);
        Assert.Empty(repository.Bookings);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_FailsWithoutPersisting()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateBookingHandler(repository, unitOfWork, new StubTimeProvider(BaseNow));

        var command = new CreateBookingCommand
        {
            ResourceId = "Room-A",
            CustomerName = "Alice Smith",
            CustomerEmail = "not-an-email",
            Start = BaseNow.AddHours(1),
            End = BaseNow.AddHours(2)
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidEmail, result.Error);
        Assert.Empty(repository.Bookings);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithStartAfterEnd_FailsWithoutPersisting()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateBookingHandler(repository, unitOfWork, new StubTimeProvider(BaseNow));

        var command = new CreateBookingCommand
        {
            ResourceId = "Room-A",
            CustomerName = "Alice Smith",
            CustomerEmail = "alice@example.com",
            Start = BaseNow.AddHours(3),
            End = BaseNow.AddHours(2)
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.InvalidDateRange, result.Error);
        Assert.Empty(repository.Bookings);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_WithStartInPast_FailsWithoutPersisting()
    {
        var repository = new InMemoryBookingRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CreateBookingHandler(repository, unitOfWork, new StubTimeProvider(BaseNow));

        var command = new CreateBookingCommand
        {
            ResourceId = "Room-A",
            CustomerName = "Alice Smith",
            CustomerEmail = "alice@example.com",
            Start = BaseNow.AddMinutes(-15),
            End = BaseNow.AddHours(1)
        };

        var result = await handler.Handle(command);

        Assert.True(result.IsFailure);
        Assert.Equal(BookingErrors.StartInPast, result.Error);
        Assert.Empty(repository.Bookings);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }
}
