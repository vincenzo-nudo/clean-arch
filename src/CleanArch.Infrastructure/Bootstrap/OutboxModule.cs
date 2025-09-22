using CleanArch.Infrastructure.Identity.Outbox;

namespace CleanArch.Infrastructure.Bootstrap;

/// <summary>
/// Registers outbox infrastructure. Today: logging writer (no persistence).
/// Tomorrow: swap to an EF writer + background worker without touching Application.
/// </summary>
public static class OutboxModule
{
    public static IServiceCollection AddOutboxModule(this IServiceCollection services)
    {
        services.AddScoped<IOutboxWriter, EfOutboxWriter>();
        services.AddHostedService<IdentityOutboxWorker>();

        return services;
    }
}