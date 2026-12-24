using Booking.Application.Bookings.Commands.CreateBooking;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace Booking.Infrastructure.Extensions;

public static class WolverineExtensions
{
    public static IHostBuilder UseBookingWolverine(this IHostBuilder host) =>
        host.UseWolverine(options =>
        {
            options.Discovery.IncludeAssembly(typeof(CreateBookingCommand).Assembly);
            options.Policies.Add<ValidationBehaviorPolicy>();
        });
}
