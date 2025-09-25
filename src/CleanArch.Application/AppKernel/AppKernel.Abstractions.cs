namespace CleanArch.Application;

// Layer: Application | Module: AppKernel
// Purpose: Transport-agnostic contracts for requests, handlers, behaviors, and cross-cutting hooks.

// Marker for any request producing a response.
public interface IRequest<TResponse> { }

// Write-side intent.
public interface ICommand<TResponse> : IRequest<TResponse> { }

// Read-side intent.
public interface IQuery<TResponse> : IRequest<TResponse> { }

// Single handler per request type.
public interface IHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

// Pipeline behavior executed around the handler.
public interface IBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next);
}

// Orchestrates behaviors and handler invocation.
public interface IUseCaseBus
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}

// Optional: validation plug-in (usually via FluentValidation).
public interface IValidator<T>
{
    Task ValidateAndThrowAsync(T instance, CancellationToken ct);
}

// Optional: per-request authorization rule.
public interface IAuthorizationRule<T>
{
    Task EnsureAsync(T request, CancellationToken ct);
}

// Outbox abstraction for integration messages.
public interface IOutboxWriter
{
    Task WriteAsync(object message, CancellationToken ct);
}

// Requests that emit messages implement this to let behaviors persist them.
public interface IProducesMessages
{
    IEnumerable<object> DequeueMessages();
}
