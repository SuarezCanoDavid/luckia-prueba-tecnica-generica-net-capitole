namespace Booking.Api.Contracts;

public sealed record CreateBookingCustomerRequest
{
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
}

public sealed record CreateBookingRequest
{
    public string ResourceId { get; init; } = string.Empty;
    public CreateBookingCustomerRequest? Customer { get; init; }
    public DateTimeOffset Start { get; init; }
    public DateTimeOffset End { get; init; }
}
