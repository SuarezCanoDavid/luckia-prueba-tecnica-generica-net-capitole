using Booking.Api.Contracts;
using Booking.Api.Extensions;
using Booking.Application.Bookings.Commands.CancelBooking;
using Booking.Application.Bookings.Commands.ConfirmBooking;
using Booking.Application.Bookings.Commands.CreateBooking;
using Booking.Application.Bookings.Dtos;
using Booking.Application.Bookings.Queries.GetBookingById;
using Booking.Application.Bookings.Queries.GetBookings;
using Booking.Domain.Common;
using Carter;
using Wolverine;

namespace Booking.Api.Endpoints;

public class BookingsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/bookings")
            .WithTags("Bookings");

        group.MapGet("/", async (
            string? resourceId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? page,
            int? pageSize,
            string? sort,
            IMessageBus bus,
            CancellationToken cancellationToken) =>
        {
            var query = new GetBookingsQuery
            {
                ResourceId = resourceId,
                From = from,
                To = to,
                Page = page ?? 1,
                PageSize = pageSize ?? 20,
                Sort = sort
            };

            var result = await bus.InvokeAsync<Result<PagedResult<BookingDto>>>(query, cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToProblemResult();
            }

            return Results.Ok(result.Value);
        })
        .WithName("GetBookings")
        .Produces<PagedResult<BookingDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id:guid}", async (Guid id, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var query = new GetBookingByIdQuery
            {
                BookingId = id
            };

            var result = await bus.InvokeAsync<Result<BookingDto>>(query, cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToProblemResult();
            }

            return Results.Ok(result.Value);
        })
        .WithName("GetBookingById")
        .Produces<BookingDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CreateBookingRequest request, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = new CreateBookingCommand
            {
                ResourceId = request.ResourceId,
                CustomerName = request.Customer?.Name ?? string.Empty,
                CustomerEmail = request.Customer?.Email ?? string.Empty,
                Start = request.Start,
                End = request.End
            };

            var result = await bus.InvokeAsync<Result<BookingDto>>(command, cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToProblemResult();
            }

            return Results.Created($"/api/bookings/{result.Value.Id}", result.Value);
        })
        .WithName("CreateBooking")
        .Produces<BookingDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/{id:guid}/confirm", async (Guid id, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = new ConfirmBookingCommand
            {
                BookingId = id
            };

            var result = await bus.InvokeAsync<Result<BookingDto>>(command, cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToProblemResult();
            }

            return Results.Ok(result.Value);
        })
        .WithName("ConfirmBooking")
        .Produces<BookingDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{id:guid}/cancel", async (Guid id, CancelBookingRequest? request, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = new CancelBookingCommand
            {
                BookingId = id,
                Reason = request?.Reason
            };

            var result = await bus.InvokeAsync<Result<BookingDto>>(command, cancellationToken);

            if (result.IsFailure)
            {
                return result.Error.ToProblemResult();
            }

            return Results.Ok(result.Value);
        })
        .WithName("CancelBooking")
        .Produces<BookingDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
