using Booking.Application.Ports;

namespace Booking.Api.Middleware;

public sealed class HttpCorrelationContext(IHttpContextAccessor httpContextAccessor) : ICorrelationContext
{
    public string CorrelationId
    {
        get
        {
            var traceId = httpContextAccessor.HttpContext?.TraceIdentifier;

            if (!string.IsNullOrWhiteSpace(traceId))
            {
                return traceId;
            }

            return Guid.NewGuid().ToString("N");
        }
    }
}
