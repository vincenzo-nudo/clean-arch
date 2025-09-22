// Program.cs — minimal, clean startup for the Starter (signup-only)
// - Application: in-process mediator kernel + handler discovery
// - Infrastructure: Identity (DbContext + ASP.NET Identity + IIdentityStore adapter)
// - API Presentation: controllers, exception filter, JSON, versioning, localization, CORS, Swagger, rate limiting

using CleanArch.Api.Bootstrap;             // API presentation module (services + middleware)
using CleanArch.Infrastructure.Bootstrap;
using CleanArch.Infrastructure.Identity.Persistence;
using FluentValidation;  // IdentityModule (Db + Identity + adapters)

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

/* Lifetime guidelines:
    -Use SCOPED for bus, behaviors, handlers (aligned with the HTTP request scope).
    - Do not make SINGLETON services that depend on SCOPED services (like DbContext).
*/

// -----------------------------
// Application layer wiring
// -----------------------------
// Register the in-process mediator bus
// The bus is SCOPED (one per HTTP request). It builds and runs the pipeline.
services.AddScoped<IUseCaseBus, InProcessUseCaseBus>();

// Discover and register all handlers: IHandler<TRequest, TResponse>
// Automatically registers all handlers as SCOPED so each use case becomes available.
services.Scan(s => s.FromAssembliesOf(typeof(InProcessUseCaseBus))
    .AddClasses(c => c.AssignableTo(typeof(IHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

// Pipeline behaviors (outer → inner)
// Registration order defines execution order (thanks to Reverse()):
// Tracing → Authorization → Validation → Outbox → Handler.

services.AddScoped(typeof(IBehavior<,>), typeof(TracingBehavior<,>));
services.AddScoped(typeof(IBehavior<,>), typeof(AuthorizationBehavior<,>));
services.AddScoped(typeof(IBehavior<,>), typeof(ValidationBehavior<,>));
services.AddScoped(typeof(IBehavior<,>), typeof(OutboxBehavior<,>));

//  Wires FluentValidation validators; ValidationBehavior triggers them before the handler.
services.AddValidatorsFromAssemblyContaining<CleanArch.Application.Identity.RegisterUser.CommandValidator>();

// -----------------------------
// Infrastructure wiring
// -----------------------------
// Registers IdentityContext (EF Core), ASP.NET Identity (GUID-based) and IIdentityStore adapter
services.AddIdentityModule(configuration);
services.AddOutboxModule();

// -----------------------------
// API presentation wiring
// -----------------------------
// Controllers, global exception filter, JSON (enums as strings), API versioning,
// localization (en-US/it-IT/es-ES/de-DE/fr-FR), CORS, Swagger, rate limiting, forwarded headers
services.AddApiPresentation();

#pragma warning disable ASP0000 
using (var tempProvider = services.BuildServiceProvider())
using (var scope = tempProvider.CreateScope())
{
    // Apply Migration (if needed) and seed initial data
    await SeedInitialData.Initialize(scope.ServiceProvider);
}
#pragma warning restore ASP0000

// --- Observability: traces + metrics + logs via OTLP ---
builder.Services.AddObservability(builder.Configuration);

// --- Health checks: liveness & readiness ---
builder.Services
    .AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), tags: new[] { "live" });


var app = builder.Build();

// -----------------------------
// HTTP pipeline
// -----------------------------
// Applies localization, forwarded headers, CORS, rate limiting, and Swagger (dev only)
app.UseApiPresentation();

// Map HTTP API endpoints (attribute routing)
app.MapControllers();

// Entry point
app.Run();
