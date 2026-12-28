using Booking.Domain.Common;

namespace Booking.Domain.Entities;

public static class BookingErrors
{
    public static readonly DomainError InvalidBookingId = new()
    {
        Code = "booking.invalid_booking_id",
        Message = "Booking ID cannot be empty.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidResourceId = new()
    {
        Code = "booking.invalid_resource_id",
        Message = "Resource ID is required.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidCustomerName = new()
    {
        Code = "booking.invalid_customer_name",
        Message = "Customer name is required and must be at most 100 characters.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidEmail = new()
    {
        Code = "booking.invalid_email",
        Message = "Customer email must have a valid format.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidDateRange = new()
    {
        Code = "booking.invalid_date_range",
        Message = "Booking start must be strictly earlier than end.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError StartInPast = new()
    {
        Code = "booking.start_in_past",
        Message = "Booking start must be in the future.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidTransition = new()
    {
        Code = "booking.invalid_transition",
        Message = "The requested booking status transition is not allowed.",
        Type = DomainErrorType.Unprocessable
    };

    public static readonly DomainError Overlap = new()
    {
        Code = "booking.overlap",
        Message = "Cannot confirm booking because it overlaps with an existing confirmed booking for the same resource.",
        Type = DomainErrorType.Conflict
    };

    public static readonly DomainError NotFound = new()
    {
        Code = "booking.not_found",
        Message = "Booking was not found.",
        Type = DomainErrorType.NotFound
    };

    public static readonly DomainError InvalidPagination = new()
    {
        Code = "booking.invalid_pagination",
        Message = "Page must be at least 1 and page size must be between 1 and 100.",
        Type = DomainErrorType.Validation
    };

    public static readonly DomainError InvalidSort = new()
    {
        Code = "booking.invalid_sort",
        Message = "Sort field is not supported.",
        Type = DomainErrorType.Validation
    };

    public static ValidationDomainError Validation(IReadOnlyDictionary<string, string[]> errors) => new()
    {
        Code = "booking.validation_error",
        Message = "One or more validation errors occurred.",
        Type = DomainErrorType.Validation,
        Errors = errors
    };
}
