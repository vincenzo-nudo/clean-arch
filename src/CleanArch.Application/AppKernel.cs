// Layer: Application | Module: Abstractions
// Purpose: Small, transport-agnostic contracts to request work (commands/queries)
// and run it through a pipeline (behaviors) before reaching the handler.

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Xml;
using static CleanArch.Application.Identity.RegisterUser;
using static System.Reflection.Metadata.BlobBuilder;

namespace CleanArch.Application;

// Marker interface for any request that returns a response.
// Examples: CreateUser.Command : IRequest<Result>, GetUser.Query : IRequest<UserDto>
public interface IRequest<TResponse> { }


// Write-side request (creates/updates/deletes). Purely semantic.
public interface ICommand<TResponse> : IRequest<TResponse> { }

// Read-side request (queries). Purely semantic.
public interface IQuery<TResponse> : IRequest<TResponse> { }

// A handler processes one specific request type and returns a response.
public interface IHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

// A behavior is a pipeline step that runs before/after the handler.
// Typical behaviors: Validation, Authorization, Tracing, Outbox.
public interface IBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next);
}

// The use case bus composes behaviors and invokes the matching handler.
// Hosts (API/Worker/SignalR) call bus.Send(...) for any request.
public interface IUseCaseBus
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}

// OPTIONAL ports for behaviors and handlers

// Validates a request and throws if invalid. Keep rules close to the use case.
public interface IValidator<T>
{
    Task ValidateAndThrowAsync(T instance, CancellationToken ct);
}

// Enforces authorization rules for a specific request.
public interface IAuthorizationRule<T>
{
    Task EnsureAsync(T request, CancellationToken ct);
}

// Outbox writer persists integration messages to be delivered by a Worker later.
public interface IOutboxWriter
{
    Task WriteAsync(object message, CancellationToken ct);
}

// If a request needs to emit integration/application messages, implement this.
// Behaviors (or handlers) can dequeue the messages and persist them to the outbox.
public interface IProducesMessages
{
    IEnumerable<object> DequeueMessages();
}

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

// 3.1 Validation: run all validators for the request, throw early if invalid.
public sealed class ValidationBehavior<TRequest, TResponse> : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // IMPORTANT: use FluentValidation's IValidator<TRequest>
    private readonly IEnumerable<FluentValidation.IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<FluentValidation.IValidator<TRequest>> validators)
        => _validators = validators;

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next)
    {
        if (!_validators.Any()) return await next();

        // Create FV context
        var context = new ValidationContext<TRequest>(request);

        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var v in _validators)
        {
            // This overload exists in FV 10+ and takes CancellationToken
            var result = await v.ValidateAsync(context, ct);
            if (!result.IsValid) failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
            throw new FluentValidation.ValidationException(failures);

        return await next();
    }
}

// 3.2 Authorization: enforce per-request policies before the handler runs.
public sealed class AuthorizationBehavior<TRequest, TResponse> : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IAuthorizationRule<TRequest>> _rules;

    public AuthorizationBehavior(IEnumerable<IAuthorizationRule<TRequest>> rules) => _rules = rules;

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next)
    {
        foreach (var r in _rules) await r.EnsureAsync(request, ct);
        return await next();
    }
}

// 3.3 Outbox: if the request produces messages, persist them after handler succeeds.
public sealed class OutboxBehavior<TRequest, TResponse> : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IOutboxWriter _outbox;

    public OutboxBehavior(IOutboxWriter outbox) => _outbox = outbox;

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next)
    {
        var response = await next();

        if (request is IProducesMessages pm)
        {
            foreach (var msg in pm.DequeueMessages())
                await _outbox.WriteAsync(msg, ct);
        }

        return response;
    }
}

// 3.4 Tracing: wrap the request in an Activity for logs/metrics(OpenTelemetry-friendly).
public sealed class TracingBehavior<TRequest, TResponse> : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ActivitySource Source = new("CleanArch.Product.Application");

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next)
    {
        using var activity = Source.StartActivity(typeof(TRequest).Name);
        try
        {
            var result = await next();
            activity?.SetTag("request.type", typeof(TRequest).FullName);
            return result;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.SetTag("exception.type", ex.GetType().Name);
            throw;
        }
    }
}
