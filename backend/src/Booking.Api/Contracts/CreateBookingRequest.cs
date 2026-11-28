namespace Booking.Api.Contracts;

public sealed record CreateBookingCustomerRequest(string Name, string Email);

public sealed record CreateBookingRequest(
    string ResourceId,
    CreateBookingCustomerRequest Customer,
    DateTimeOffset Start,
    DateTimeOffset End);
