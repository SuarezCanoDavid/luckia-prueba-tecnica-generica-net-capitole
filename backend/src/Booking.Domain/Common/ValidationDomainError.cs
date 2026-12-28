namespace Booking.Domain.Common;

public sealed record ValidationDomainError : DomainError
{
    public required IReadOnlyDictionary<string, string[]> Errors { get; init; }
}
