// Program.cs — minimal, clean startup for the Starter (signup-only)
// - Application: in-process mediator kernel + handler discovery
// - Infrastructure: Identity (DbContext + ASP.NET Identity + IIdentityStore adapter)
// - API Presentation: controllers, exception filter, JSON, versioning, localization, CORS, Swagger, rate limiting

using CleanArch.Api.Bootstrap;             // API presentation module (services + middleware)
using CleanArch.Infrastructure.Bootstrap;
using CleanArch.Infrastructure.Identity.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;  // IdentityModule (Db + Identity + adapters)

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

// --- Observability: traces + metrics + logs via OTLP ---
builder.Services.AddObservability(builder.Configuration);

// --- Health checks: liveness & readiness ---
var health = builder.Services.AddHealthChecks()
    // Liveness: process is up
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    // Readiness: DB reachable via EF DbContext (preferred over raw socket)
    .AddDbContextCheck<IdentityContext>("db", tags: new[] { "ready" });


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Apply Migration (if needed) and seed initial data
    await SeedInitialData.Initialize(scope.ServiceProvider);
}

// Health endpoints
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("live")
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("ready"),
    // Return a compact JSON payload to help debugging
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                error = e.Value.Exception?.Message,
                durationMs = (int)e.Value.Duration.TotalMilliseconds
            })
        };
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
});


// -----------------------------
// HTTP pipeline
// -----------------------------
// Applies localization, forwarded headers, CORS, rate limiting, and Swagger (dev only)
app.UseApiPresentation();

// Map HTTP API endpoints (attribute routing)
app.MapControllers();

// Entry point
app.Run();

public partial class Program { } // expose Program to integration tests