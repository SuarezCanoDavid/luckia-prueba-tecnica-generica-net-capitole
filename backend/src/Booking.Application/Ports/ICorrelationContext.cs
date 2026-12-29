namespace Booking.Application.Ports;

public interface ICorrelationContext
{
    string CorrelationId { get; }
}
