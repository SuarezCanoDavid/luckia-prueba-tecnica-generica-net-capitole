using System.Net.Mail;
using Booking.Domain.Common;
using Booking.Domain.Entities;

namespace Booking.Domain.ValueObjects;

public sealed record Email
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Failure<Email>(BookingErrors.InvalidEmail);
        }

        var normalized = value.Trim().ToLowerInvariant();
        
        if (normalized.Contains(' '))
        {
            return Result.Failure<Email>(BookingErrors.InvalidEmail);
        }

        if (!IsValidFormat(normalized))
        {
            return Result.Failure<Email>(BookingErrors.InvalidEmail);
        }

        return Result.Success(new Email(normalized));
    }

    private static bool IsValidFormat(string email) =>
        MailAddress.TryCreate(email, out var mailAddress) &&
        string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase) &&
        mailAddress.Host.Contains('.');

    public override string ToString() => Value;
}
