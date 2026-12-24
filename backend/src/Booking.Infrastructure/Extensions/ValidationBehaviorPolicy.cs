using Booking.Application.Behaviors;
using Booking.Application.Common;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using Wolverine.Configuration;
using Wolverine.Runtime.Handlers;

namespace Booking.Infrastructure.Extensions;

public sealed class ValidationBehaviorPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        var commandChains = chains.Where(chain => typeof(ICommand).IsAssignableFrom(chain.MessageType));

        foreach (var chain in commandChains)
        {
            var behaviorType = typeof(ValidationBehavior<>).MakeGenericType(chain.MessageType);
            var methodCall = new MethodCall(behaviorType, nameof(ValidationBehavior<>.ValidateAsync));

            chain.Middleware.Add(methodCall);
        }
    }
}
