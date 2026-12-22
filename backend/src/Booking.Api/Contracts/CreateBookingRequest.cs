namespace Booking.Api.Contracts;

public sealed record CreateBookingCustomerRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
}

public sealed record CreateBookingRequest
{
    public required string ResourceId { get; init; }
    public required CreateBookingCustomerRequest Customer { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
