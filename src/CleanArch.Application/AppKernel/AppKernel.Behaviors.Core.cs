using FluentValidation.Results;

namespace CleanArch.Application;

// Layer: Application | Module: AppKernel.Behaviors (Core)
// Purpose: Core behaviors for validation and authorization.



// 1) Validation: run all registered FluentValidation validators.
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

// 2) Authorization: enforce all rules before the handler runs.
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
