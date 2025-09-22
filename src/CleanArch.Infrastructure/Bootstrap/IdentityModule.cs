using CleanArch.Infrastructure.Email;
using CleanArch.Infrastructure.Identity.Persistence;
using CleanArch.Infrastructure.Identity.Stores;
using CleanArch.Infrastructure.Notifications;
using CleanArch.Infrastructure.Providers;
using Microsoft.Extensions.Options;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace CleanArch.Infrastructure.Bootstrap;

public static class IdentityModule
{
    /// <summary>
    /// Registers Identity EF DbContext, ASP.NET Identity (GUID-based), token providers,
    /// and your Identity-related services (IdentityManager, UsersManager).
    /// Reads the connection string "Identity" from IConfiguration.
    /// </summary>
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DbOptions>()
            .Bind(configuration.GetSection("DbOptions"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "DbOptions.ConnectionString is required")
            .Validate(o => Enum.IsDefined(typeof(DatabaseType), o.DatabaseType), "DbOptions.DatabaseType is invalid")
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection("EmailOptions"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.EmailUsername), "EmailOptions.EmailUsername is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.EmailPassword), "EmailOptions.EmailPassword is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.EmailServer), "EmailOptions.EmailServer is required")
            .Validate(o => o.EmailPort > 0, "EmailOptions.EmailPort is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.EmailSenderName), "EmailOptions.EmailSenderName is required")
            .ValidateOnStart();

        services.AddOptions<ProductOptions>()
            .Bind(configuration.GetSection("ProductOptions"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Name), "ProductOptions.Name is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.WebSite), "ProductOptions.WebSite is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.SupportEmail), "ProductOptions.SupportEmail is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.FrontendBaseUrl), "ProductOptions.FrontendBaseUrl is required")
            .ValidateOnStart();

    

    services.AddDbContext<IdentityContext>((sp, opt) =>
        {
            var db = sp.GetRequiredService<IOptions<DbOptions>>().Value;

            switch (db.DatabaseType)
            {
                case DatabaseType.PostgreSql:
                    opt.UseNpgsql(db.ConnectionString!)
                       .UseSnakeCaseNamingConvention()
                       .ConfigureWarnings(w => w
                           .Ignore(RelationalEventId.CommandExecuting)
                           .Ignore(RelationalEventId.CommandExecuted)
                           .Ignore(RelationalEventId.CommandCreated)
                           .Ignore(CoreEventId.ContextInitialized)
                           .Ignore(CoreEventId.SensitiveDataLoggingEnabledWarning));
                    break;
                default:
                    throw new NotSupportedException($"Unsupported provider: {db.DatabaseType}");
            }
        });
        // 2) ASP.NET Identity (GUID) — API-friendly (no UI cookies)
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                // SignIn / User rules
                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = true;

                // Password rules
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;

                // Lockout rules
                options.Lockout.AllowedForNewUsers = false;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole<Guid>>()                   // roles with Guid
            .AddEntityFrameworkStores<IdentityContext>()      // EF stores
            .AddSignInManager()                               // needed for password sign-in flows
            .AddDefaultTokenProviders();                      // DataProtector, Email, etc.

        services.AddDataProtection();
        services.AddScoped<IIdentityStore, AspNetIdentityStore>();

        services.AddScoped<IEmailTemplateProvider, FileEmailTemplateProvider>();
        services.AddScoped<IEmailSenderKit, EmailSenderKit>();
        services.AddScoped<IEmailService, EmailService>();

        return services;
    }
}

 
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

        return services;
    }
}
