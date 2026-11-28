namespace Booking.Domain.Common;

public sealed record DomainError(string Code, string Message, DomainErrorType Type)
{
    public static readonly DomainError None = new(string.Empty, string.Empty, DomainErrorType.Validation);
}
