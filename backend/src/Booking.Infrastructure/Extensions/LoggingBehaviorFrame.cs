using Booking.Application.Behaviors;
using Booking.Domain.Common;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using JasperFx.CodeGeneration.Model;
using JasperFx.Core.Reflection;

namespace Booking.Infrastructure.Extensions;

// Custom JasperFx/Wolverine codegen frame inserted at the start of every command/query handler chain.
// Wraps the rest of the pipeline (including ValidationBehavior and ValidationShortCircuitFrame)
// in try/finally so execution time and outcome are always logged — even on early return or exception.
internal sealed class LoggingBehaviorFrame(Type messageType, Variable? handlerReturnVariable) : SyncFrame
{
    private Variable? _behaviorVariable;

    // Unique local variable name shared with ValidationShortCircuitFrame so the short-circuit
    // path can store its failed Result before returning and entering the finally block.
    public string ResultVariableName { get; } = $"loggingResult_{Guid.NewGuid():N}";

    // Declares LoggingBehavior<TMessage> as a dependency so JasperFx injects it from DI
    // into Wolverine's generated handler class.
    public override IEnumerable<Variable> FindVariables(IMethodVariables chain)
    {
        var behaviorType = typeof(LoggingBehavior<>).MakeGenericType(messageType);
        _behaviorVariable = chain.FindVariable(behaviorType);

        yield return _behaviorVariable;
    }

    // Emits the start log, declares the nullable Result holder, executes the rest of the chain
    // inside try { ... }, and logs elapsed duration + outcome inside finally { ... }.
    public override void GenerateCode(GeneratedMethod method, ISourceWriter writer)
    {
        var startVar = $"loggingStart_{Guid.NewGuid():N}";
        var resultTypeName = typeof(Result).FullNameInCode();

        writer.Write($"var {startVar} = {_behaviorVariable!.Usage}.{nameof(LoggingBehavior<>.LogStarted)}();");
        writer.Write($"{resultTypeName}? {ResultVariableName} = null;");
        writer.Write("BLOCK:try");

        // Emit validation, short-circuit frame, handler invocation, and EnqueueCascadingAsync.
        Next?.GenerateCode(method, writer);

        // On the normal (non-short-circuited) path, capture the handler's returned Result.
        if (handlerReturnVariable is not null && typeof(Result).IsAssignableFrom(handlerReturnVariable.VariableType))
        {
            writer.Write($"{ResultVariableName} = {handlerReturnVariable.Usage};");
        }

        writer.FinishBlock();
        writer.Write("BLOCK:finally");
        // Always runs — whether the handler returned, validation short-circuited, or an exception escaped.
        writer.Write($"{_behaviorVariable.Usage}.{nameof(LoggingBehavior<>.LogCompleted)}({startVar}, {ResultVariableName});");
        writer.FinishBlock();
    }
}
