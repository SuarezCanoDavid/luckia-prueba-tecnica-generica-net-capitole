using Booking.Domain.Common;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using JasperFx.CodeGeneration.Model;
using JasperFx.Core.Reflection;
using Wolverine.Runtime;

namespace Booking.Infrastructure.Extensions;

// Custom JasperFx/Wolverine codegen frame inserted right after ValidationBehavior<T>.ValidateAsync.
// Because Wolverine compiles each command handler into a generated C# class at runtime,
// this frame emits the `if (domainError != null) { ... return; }` guard directly into that method.
internal sealed class ValidationShortCircuitFrame(Variable errorVariable, Type handlerReturnType, string? loggingResultVariableName = null) : AsyncFrame
{
    private Variable? _contextVariable;

    // Declares the variables this frame depends on so JasperFx resolves them in the generated method.
    public override IEnumerable<Variable> FindVariables(IMethodVariables chain)
    {
        // Wolverine's generated handler receives MessageContext, which is how return values
        // are delivered back to bus.InvokeAsync<T>(...) callers.
        _contextVariable = chain.FindVariable(typeof(MessageContext));

        yield return errorVariable;
        yield return _contextVariable;
    }

    // Emits the actual C# code for the short-circuit check, then delegates to the rest of the pipeline.
    public override void GenerateCode(GeneratedMethod method, ISourceWriter writer)
    {
        var failureExpression = BuildFailureExpression();

        writer.Write($"BLOCK:if ({errorVariable.Usage} != null)");

        if (loggingResultVariableName is not null)
        {
            var failureVar = $"validationFailure_{Guid.NewGuid():N}";
            writer.Write($"var {failureVar} = {failureExpression};");
            writer.Write($"{loggingResultVariableName} = {failureVar};");
            // Deliver the failed Result as the handler's response without throwing an exception
            // (avoids Wolverine logging client validation errors at Error level with stack traces/PII).
            writer.Write($"await {_contextVariable!.Usage}.{nameof(MessageContext.EnqueueCascadingAsync)}({failureVar}).ConfigureAwait(false);");
        }
        else
        {
            writer.Write($"await {_contextVariable!.Usage}.{nameof(MessageContext.EnqueueCascadingAsync)}({failureExpression}).ConfigureAwait(false);");
        }

        // Exit before the command handler is constructed or executed.
        writer.Write("return;");
        writer.FinishBlock();

        // Validation passed (domainError == null): continue emitting the next frame (the handler).
        Next?.GenerateCode(method, writer);
    }

    // Builds either `Result.Failure<TValue>(domainError)` or `Result.Failure(domainError)`
    // to match the exact return type declared by the command handler.
    private string BuildFailureExpression()
    {
        var resultTypeName = typeof(Result).FullNameInCode();

        if (handlerReturnType.IsGenericType && handlerReturnType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueTypeName = handlerReturnType.GetGenericArguments()[0].FullNameInCode();

            return $"{resultTypeName}.{nameof(Result.Failure)}<{valueTypeName}>({errorVariable.Usage})";
        }

        return $"{resultTypeName}.{nameof(Result.Failure)}({errorVariable.Usage})";
    }
}
