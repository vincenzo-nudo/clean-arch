namespace CleanArch.Application;

// Layer: Application | Module: AppKernel.Behaviors (Operational)
// Purpose: Operational behaviors for outbox persistence and tracing.


// 3) Outbox: persist produced messages after successful handler execution.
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

// 4) Tracing: create an Activity per request for logs and metrics correlation.
public sealed class TracingBehavior<TRequest, TResponse> : IBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ActivitySource Source = new("CleanArch.Application");

    public async Task<TResponse> Handle(TRequest request, CancellationToken ct, Func<Task<TResponse>> next)
    {
        using var activity = Source.StartActivity(typeof(TRequest).Name, ActivityKind.Internal);
        try
        {
            activity?.SetTag("request.type", typeof(TRequest).FullName);
            var result = await next();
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
