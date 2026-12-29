using Booking.Application.Behaviors;
using Booking.Application.Common;
using Booking.Domain.Common;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using Wolverine.Configuration;
using Wolverine.Runtime.Handlers;

namespace Booking.Infrastructure.Extensions;

// Wolverine handler policy that runs at startup during handler code generation.
// Automatically attaches ValidationBehavior<TCommand>.ValidateAsync and the short-circuit
// frame to every ICommand handler, keeping Booking.Application free of Wolverine dependencies.
public sealed class ValidationBehaviorPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        // Only apply validation middleware to commands (not queries or domain/integration events).
        var commandChains = chains.Where(chain => typeof(ICommand).IsAssignableFrom(chain.MessageType));

        foreach (var chain in commandChains)
        {
            // Wolverine unwraps Task<T>, so ReturnVariable.VariableType is the handler's Result or Result<T>.
            var handlerReturnType = chain.Handlers.FirstOrDefault()?.ReturnVariable?.VariableType;

            // Fail fast at startup if a command handler does not return Result / Result<T>,
            // because ValidationShortCircuitFrame needs to emit a matching Result.Failure(...) call.
            if (handlerReturnType is null || !typeof(Result).IsAssignableFrom(handlerReturnType))
            {
                throw new InvalidOperationException(
                    $"Command handler for {chain.MessageType.Name} must return {nameof(Result)} or {nameof(Result)}<T> to use {nameof(ValidationBehaviorPolicy)}.");
            }

            var behaviorType = typeof(ValidationBehavior<>).MakeGenericType(chain.MessageType);
            var methodCall = new MethodCall(behaviorType, nameof(ValidationBehavior<>.ValidateAsync));

            // Feed the DomainError? return value of ValidateAsync into the short-circuit frame,
            // and share LoggingBehaviorFrame's result variable (if registered) so validation failures are logged.
            var loggingResultVariableName = chain.Middleware
                .OfType<LoggingBehaviorFrame>()
                .FirstOrDefault()?.ResultVariableName;

            var shortCircuitFrame = new ValidationShortCircuitFrame(methodCall.ReturnVariable!, handlerReturnType, loggingResultVariableName);

            // Order matters: ValidateAsync must run immediately before the short-circuit check.
            chain.Middleware.Add(methodCall);
            chain.Middleware.Add(shortCircuitFrame);
        }
    }
}
