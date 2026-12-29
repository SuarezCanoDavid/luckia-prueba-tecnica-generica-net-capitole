using Booking.Application.Behaviors;
using Booking.Application.Bookings.Commands.CreateBooking;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Booking.Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateBookingCommandValidator>(ServiceLifetime.Singleton);
        services.AddSingleton(typeof(ValidationBehavior<>));
        services.AddSingleton(typeof(LoggingBehavior<>));

        return services;
    }
}
