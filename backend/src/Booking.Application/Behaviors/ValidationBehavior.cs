using Booking.Domain.Common;
using Booking.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;

namespace Booking.Application.Behaviors;

public sealed class ValidationBehavior<TCommand>(IEnumerable<IValidator<TCommand>> validators)
{
    public async Task<DomainError?> ValidateAsync(TCommand command, CancellationToken cancellationToken = default)
    {
        var failures = new List<ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(command, cancellationToken);

            if (!result.IsValid)
            {
                failures.AddRange(result.Errors);
            }
        }

        if (failures.Count == 0)
        {
            return null;
        }

        var errors = failures
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).Distinct().ToArray()
            );

        return BookingErrors.Validation(errors);
    }
}
