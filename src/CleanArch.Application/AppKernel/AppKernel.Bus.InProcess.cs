// Layer: Application | Module: Abstractions
// Purpose: Small, transport-agnostic contracts to request work (commands/queries)
// and run it through a pipeline (behaviors) before reaching the handler.

namespace CleanArch.Application;

public sealed class InProcessUseCaseBus : IUseCaseBus
{
    private readonly IServiceProvider _sp;

    public InProcessUseCaseBus(IServiceProvider sp) => _sp = sp;
    /*
        What this Send method does and how it works

        Goal
        - Execute a use case (request) by dynamically resolving its handler and wrapping it
          with a behavior pipeline (tracing, auth, validation, outbox, …), all in-process.

        Steps (actual execution order):
        1) Handler resolution:
           - Builds the IHandler<TRequest, TResponse> type from the runtime request type.
           - Resolves it from DI.If missing, DI throws.
           - 'dynamic' enables calling Handle(request, ct) without compile-time generic knowledge.

        2) Behavior resolution:
           - Builds IBehavior<TRequest, TResponse> and asks DI for all registrations.
           - Applies Reverse() so the** first registered behavior** runs** outermost**.
             Example: registered[Tracing, Authorization, Validation, Outbox] →
             execution order is Tracing → Authorization → Validation → Outbox → Handler.

        3) Pipeline composition:
           - Starts from a terminal delegate that calls the handler directly.
           - Uses Aggregate to wrap behaviors around the terminal (middleware pattern),
             resulting in behaviorN(...(behavior2(behavior1(handler)))).

        4) Execution:
           - Invokes the composed pipeline and returns TResponse(Task<TResponse>).
           - The CancellationToken flows through every layer.

        Notes on orchestration & testability:
        - The bus mediates between API and Application: controllers send requests to the bus; the bus runs the pipeline.
        - Each behavior is independent and easy to test/mix; ordering is controlled by DI registration.

        Common pitfalls:
        - Forgetting to register the handler (DI will throw).
        - Using lifetimes inconsistent with the pipeline(SCOPED is recommended here).
        */
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        // Resolve handler T: IHandler<TRequest, TResponse>
        var handlerType = typeof(IHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        dynamic handler = _sp.GetRequiredService(handlerType);

        // Resolve behaviors IEnumerable<IBehavior<TRequest, TResponse>> (may be empty)
        var behaviorType = typeof(IBehavior<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var behaviors = ((System.Collections.IEnumerable)_sp.GetServices(behaviorType))
                        .Cast<dynamic>()
                        .Reverse()             // reverse so first registered runs outermost
                        .ToArray();

        // Terminal delegate = the handler itself
        Func<Task<TResponse>> terminal = () => handler.Handle((dynamic)request, ct);

        // Fold the pipeline: behaviorN(...(behavior2(behavior1(handler))))
        Func<Task<TResponse>> pipeline = behaviors.Aggregate(terminal, (next, behavior) =>
            () => behavior.Handle((dynamic)request, ct, next));

        return pipeline();
    }
}
