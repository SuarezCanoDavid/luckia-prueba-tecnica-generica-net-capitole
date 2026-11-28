using Booking.Application.Ports;
using Booking.Domain.Common;

namespace Booking.Application.Tests.Fakes;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }
    public Result NextResult { get; set; } = Result.Success();

    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(NextResult);
    }
}
