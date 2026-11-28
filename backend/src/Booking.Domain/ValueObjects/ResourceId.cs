using Booking.Domain.Common;
using Booking.Domain.Entities;

namespace Booking.Domain.ValueObjects;

public sealed record ResourceId
{
    public string Value { get; }

    private ResourceId(string value) => Value = value;

    public static Result<ResourceId> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Failure<ResourceId>(BookingErrors.InvalidResourceId);
        }

        return Result.Success(new ResourceId(value.Trim()));
    }

    public override string ToString() => Value;
}
