namespace Booking.Application.Bookings.Queries.GetBookings;

public enum BookingSortField
{
    Start,
    End,
    CreatedAt,
    ResourceId,
    Status
}

public sealed record BookingSort
{
    public static readonly BookingSort Default = new()
    {
        Field = BookingSortField.Start,
        Descending = false
    };

    public required BookingSortField Field { get; init; }
    public bool Descending { get; init; }

    public static bool TryParse(string? raw, out BookingSort sort)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            sort = Default;

            return true;
        }

        var trimmed = raw.Trim();
        var descending = trimmed.StartsWith('-');
        var fieldName = descending ? trimmed[1..] : trimmed;

        var field = fieldName.ToLowerInvariant() switch
        {
            "start" => BookingSortField.Start,
            "end" => BookingSortField.End,
            "createdat" => BookingSortField.CreatedAt,
            "resourceid" => BookingSortField.ResourceId,
            "status" => BookingSortField.Status,
            _ => (BookingSortField?)null
        };

        if (field is null)
        {
            sort = Default;

            return false;
        }

        sort = new BookingSort
        {
            Field = field.Value,
            Descending = descending
        };

        return true;
    }
}
