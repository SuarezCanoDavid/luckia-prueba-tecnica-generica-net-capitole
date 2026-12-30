namespace Booking.Notifications.Worker.Options;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string Username { get; init; } = "bookings";
    public string Password { get; init; } = "bookings";
}
