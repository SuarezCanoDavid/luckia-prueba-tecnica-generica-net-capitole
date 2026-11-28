using Booking.Domain.Common;

namespace Booking.Api.Extensions;

public static class ResultExtensions
{
    public static IResult ToProblemResult(this DomainError error)
    {
        var (statusCode, title) = error.Type switch
        {
            DomainErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation error"),
            DomainErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource not found"),
            DomainErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            DomainErrorType.Unprocessable => (StatusCodes.Status422UnprocessableEntity, "Unprocessable entity"),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error")
        };

        return Results.Problem(
            detail: error.Message,
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code
            });
    }
}
