namespace Booking.Domain.Common;

public sealed record DomainError
{
    public static readonly DomainError None = new()
    {
        Code = string.Empty,
        Message = string.Empty,
        Type = DomainErrorType.Validation
    };

    public required string Code { get; init; }
    public required string Message { get; init; }
    public required DomainErrorType Type { get; init; }
}
