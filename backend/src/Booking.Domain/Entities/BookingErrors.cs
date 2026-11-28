using Booking.Domain.Common;

namespace Booking.Domain.Entities;

public static class BookingErrors
{
    public static readonly DomainError InvalidBookingId = new(
        "booking.invalid_booking_id",
        "Booking ID cannot be empty.",
        DomainErrorType.Validation);

    public static readonly DomainError InvalidResourceId = new(
        "booking.invalid_resource_id",
        "Resource ID is required.",
        DomainErrorType.Validation);

    public static readonly DomainError InvalidCustomerName = new(
        "booking.invalid_customer_name",
        "Customer name is required and must be at most 100 characters.",
        DomainErrorType.Validation);

    public static readonly DomainError InvalidEmail = new(
        "booking.invalid_email",
        "Customer email must have a valid format.",
        DomainErrorType.Validation);

    public static readonly DomainError InvalidDateRange = new(
        "booking.invalid_date_range",
        "Booking start must be strictly earlier than end.",
        DomainErrorType.Validation);

    public static readonly DomainError StartInPast = new(
        "booking.start_in_past",
        "Booking start must be in the future.",
        DomainErrorType.Validation);

    public static readonly DomainError InvalidTransition = new(
        "booking.invalid_transition",
        "The requested booking status transition is not allowed.",
        DomainErrorType.Unprocessable);

    public static readonly DomainError Overlap = new(
        "booking.overlap",
        "Cannot confirm booking because it overlaps with an existing confirmed booking for the same resource.",
        DomainErrorType.Conflict);

    public static readonly DomainError NotFound = new(
        "booking.not_found",
        "Booking was not found.",
        DomainErrorType.NotFound);
}
