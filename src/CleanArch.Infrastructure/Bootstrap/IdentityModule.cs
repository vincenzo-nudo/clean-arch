using CleanArch.Infrastructure.Identity.Persistence;
using CleanArch.Infrastructure.Identity.Stores;
using CleanArch.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Data;
using System.Threading;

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
        return services;
    }
}
