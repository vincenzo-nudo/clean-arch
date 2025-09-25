using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics.Metrics;

namespace CleanArch.Infrastructure.Bootstrap;

public static class ObservabilityModule
{
    // ActivitySource & Meter names you’ll use in your code (Handlers, Workers, etc.)
    public const string AppActivitySource = "CleanArch.Application";
    public const string IdentityActivitySource = "CleanArch.Identity";
    public const string IdentityOutboxMeter = "CleanArch.Identity.Outbox";

    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection("Otel");
        var serviceName = section["ServiceName"] ?? "CleanArch.Api";
        var serviceVersion = section["ServiceVersion"] ?? "1.0.0";
        var endpoint = section["Endpoint"]; // may be null in local if you only want console
        var enableTraces = bool.TryParse(section["EnableTraces"], out var et) ? et : true;
        var enableMetrics = bool.TryParse(section["EnableMetrics"], out var em) ? em : true;
        var enableLogs = bool.TryParse(section["EnableLogs"], out var el) ? el : true;
        var sampling = double.TryParse(section["Sampling"], out var s) ? s : 1.0;

        // Shared resource: used by traces/metrics/logs
        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(serviceName: serviceName, serviceVersion: serviceVersion)
            .AddTelemetrySdk();

        // ---- TRACES ----
        if (enableTraces)
        {
            services.AddOpenTelemetry()
                .ConfigureResource(rb => rb.AddService(serviceName, serviceVersion))
                .WithTracing(b =>
                {
                    b
                    .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(sampling)))
                    .AddAspNetCoreInstrumentation(o =>
                    {
                        o.RecordException = true;
                        o.EnrichWithHttpRequest = (activity, request) =>
                        {
                            activity.SetTag("http.client_ip", request.HttpContext.Connection.RemoteIpAddress?.ToString());
                        };
                    })
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation() // capture EF Core DB spans
                    .AddSource(AppActivitySource)
                    .AddSource(IdentityActivitySource);

                    if (!string.IsNullOrWhiteSpace(endpoint))
                        b.AddOtlpExporter(o => o.Endpoint = new Uri(endpoint));
                });
        }

        // ---- METRICS ----
        if (enableMetrics)
        {
            services.AddOpenTelemetry()
                .ConfigureResource(rb => rb.AddService(serviceName, serviceVersion))
                .WithMetrics(b =>
                {
                    b
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()                    
                    .AddMeter(IdentityOutboxMeter);

                    if (!string.IsNullOrWhiteSpace(endpoint))
                        b.AddOtlpExporter(o => o.Endpoint = new Uri(endpoint));

                    b.AddMeter(
                      "Microsoft.AspNetCore.Hosting",
                      "Microsoft.AspNetCore.Server.Kestrel",
                      "System.Net.Http"
                    );
                });
        }

        // ---- LOGS ----
        services.AddLogging(lb =>
        {
            lb.ClearProviders(); // keep logs clean & structured
            if (enableLogs && !string.IsNullOrWhiteSpace(endpoint))
            {
                lb.AddOpenTelemetry(o =>
                {
                    o.IncludeFormattedMessage = true;
                    o.IncludeScopes = true;
                    o.ParseStateValues = true;
                    o.SetResourceBuilder(resourceBuilder);
                    o.AddOtlpExporter(exp => exp.Endpoint = new Uri(endpoint));
                });
            }
            else
            {
                // Fallback: human-friendly console for dev
                lb.AddSimpleConsole(opt => { opt.TimestampFormat = "[HH:mm:ss] "; });
            }
        });

        services.AddSingleton(sp =>
        {
            var factory = sp.GetRequiredService<IMeterFactory>();
            var meter = factory.Create("CleanArch.Identity");
            return new CleanArch.Application.IdentityMetrics(meter);
        });

        return services;
    }
}