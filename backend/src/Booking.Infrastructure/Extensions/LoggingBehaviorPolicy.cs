using Booking.Application.Common;
using JasperFx;
using JasperFx.CodeGeneration;
using Wolverine.Configuration;
using Wolverine.Runtime.Handlers;

namespace Booking.Infrastructure.Extensions;

// Wolverine handler policy that runs at startup during handler code generation.
// Attaches LoggingBehaviorFrame to every command and query discovered in Booking.Application.
public sealed class LoggingBehaviorPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        var applicationAssembly = typeof(ICommand).Assembly;
        var applicationChains = chains.Where(chain => chain.MessageType.Assembly == applicationAssembly);

        foreach (var chain in applicationChains)
        {
            var handlerReturnVariable = chain.Handlers.FirstOrDefault()?.ReturnVariable;
            var loggingFrame = new LoggingBehaviorFrame(chain.MessageType, handlerReturnVariable);

            chain.Middleware.Add(loggingFrame);
        }
    }
}
