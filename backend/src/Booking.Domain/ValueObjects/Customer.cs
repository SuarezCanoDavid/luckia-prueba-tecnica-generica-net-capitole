using Booking.Domain.Common;
using Booking.Domain.Entities;

namespace Booking.Domain.ValueObjects;

public sealed record Customer
{
    public const int MaxNameLength = 100;

    public string Name { get; }
    public Email Email { get; }

    private Customer(string name, Email email)
    {
        Name = name;
        Email = email;
    }

    public static Result<Customer> Create(string? name, Email email)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Customer>(BookingErrors.InvalidCustomerName);
        }

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            return Result.Failure<Customer>(BookingErrors.InvalidCustomerName);
        }

        return Result.Success(new Customer(trimmedName, email));
    }

    public static Result<Customer> Create(string? name, string? email)
    {
        var emailResult = Email.Create(email);

        if (emailResult.IsFailure)
        {
            return Result.Failure<Customer>(emailResult.Error);
        }

        return Create(name, emailResult.Value);
    }
}
