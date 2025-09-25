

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

        services.AddOptions<SignupOtpOptions>()
            .Bind(configuration.GetSection("SignupOtpOptions"))
            .Validate(o => o.OtpCodeDigits > 0 && o.OtpWindowMinutes > 0 && o.OtpMaxAttempts > 0, "Invalid OTP settings")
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
        services.AddScoped<IOtpChallengeStore, OtpChallengeStore>();

        services.AddScoped<IEmailTemplateProvider, FileEmailTemplateProvider>();
        services.AddScoped<IEmailSenderKit, EmailSenderKit>();
        services.AddScoped<IEmailService, EmailService>();
                

        return services;
    }
}
