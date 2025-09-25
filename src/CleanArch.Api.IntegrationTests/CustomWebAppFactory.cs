
using CleanArch.Infrastructure.Options;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace CleanArch.Api.IntegrationTests;
public sealed class CustomWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly IContainer _pg = new ContainerBuilder()
       .WithImage("postgres:15-alpine")
       .WithEnvironment("POSTGRES_USER", "postgres")
       .WithEnvironment("POSTGRES_PASSWORD", "postgres")
       .WithEnvironment("POSTGRES_DB", "testdb")
       .WithPortBinding(0, 5432)
       .WithWaitStrategy(Wait.ForUnixContainer().UntilExternalTcpPortIsAvailable(5432))
       .Build();

    public string ConnectionString { get; private set; } = string.Empty;
    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        var host = _pg.Hostname;
        var port = _pg.GetMappedPublicPort(5432);
        ConnectionString = $"Host={host};Port={port};Database=testdb;Username=postgres;Password=postgres;Pooling=true;";

        // Feed options via environment variables (double underscore for nesting)
        // DbOptions (required)
        Environment.SetEnvironmentVariable("DbOptions__ConnectionString", ConnectionString);
        Environment.SetEnvironmentVariable("DbOptions__DatabaseType", "PostgreSql"); // matches your enum value

        // EmailOptions (all required)
        Environment.SetEnvironmentVariable("EmailOptions__EmailUsername", "test-user");
        Environment.SetEnvironmentVariable("EmailOptions__EmailPassword", "test-pass");
        Environment.SetEnvironmentVariable("EmailOptions__EmailServer", "127.0.0.1");
        Environment.SetEnvironmentVariable("EmailOptions__EmailPort", "2525");
        Environment.SetEnvironmentVariable("EmailOptions__EmailSenderName", "CleanArch Tests");

        // ProductOptions (all required)
        Environment.SetEnvironmentVariable("ProductOptions__Name", "CleanArch");
        Environment.SetEnvironmentVariable("ProductOptions__WebSite", "https://example.test");
        Environment.SetEnvironmentVariable("ProductOptions__SupportEmail", "support@example.test");
        Environment.SetEnvironmentVariable("ProductOptions__FrontendBaseUrl", "https://app.example.test");

        // SignupOtpOptions (required: digits/window/attempts > 0)
        Environment.SetEnvironmentVariable("SignupOtpOptions__OtpCodeDigits", "6");
        Environment.SetEnvironmentVariable("SignupOtpOptions__OtpWindowMinutes", "10");
        Environment.SetEnvironmentVariable("SignupOtpOptions__OtpMaxAttempts", "5");

      

        await EnsureDatabaseIsReachable(ConnectionString);
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Inject our dynamic test configuration (DB etc.)
        builder.ConfigureAppConfiguration((ctx, cfg) =>
        {
            var dict = new Dictionary<string, string?>
            {
                // DbOptions
                ["DbOptions:ConnectionString"] = ConnectionString,
                ["DbOptions:DatabaseType"] = "PostgreSql",

                // EmailOptions
                ["EmailOptions:EmailUsername"] = "test-user",
                ["EmailOptions:EmailPassword"] = "test-pass",
                ["EmailOptions:EmailServer"] = "127.0.0.1",
                ["EmailOptions:EmailPort"] = "2525",
                ["EmailOptions:EmailSenderName"] = "CleanArch Tests",

                // ProductOptions
                ["ProductOptions:Name"] = "CleanArch",
                ["ProductOptions:WebSite"] = "https://example.test",
                ["ProductOptions:SupportEmail"] = "support@example.test",
                ["ProductOptions:FrontendBaseUrl"] = "https://app.example.test",

                // SignupOtpOptions
                ["SignupOtpOptions:OtpCodeDigits"] = "6",
                ["SignupOtpOptions:OtpWindowMinutes"] = "10",
                ["SignupOtpOptions:OtpMaxAttempts"] = "5",

                // Telemetry for tests
                ["Otel:Endpoint"] = "",
                ["Otel:Sampling"] = "1.0",

                
            };
            cfg.AddInMemoryCollection(dict!);
        });

        builder.ConfigureServices(services =>
        {
            

            // Disable the outbox worker so rows remain available for assertions.
            // We remove any IHostedService whose type name contains "IdentityOutboxWorker".
            var hosted = services.Where(d =>
                    d.ServiceType == typeof(IHostedService) &&
                    (d.ImplementationType?.Name?.Contains("IdentityOutboxWorker") ?? false))
                .ToList();
            foreach (var d in hosted) services.Remove(d);

            // Build provider to run migrations for all registered DbContexts.
            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();

            // Find all registered DbContext types from the service collection
            var dbContextTypes = services
                .Where(d => d.ServiceType.IsGenericType &&
                            d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>))
                .Select(d => d.ServiceType.GenericTypeArguments[0]) // TContext
                .Distinct()
                .ToList();

            foreach (var ctxType in dbContextTypes)
            {
                // Resolve the concrete DbContext instance from DI
                var ctx = scope.ServiceProvider.GetService(ctxType) as DbContext;
                if (ctx is null) continue;

                // Apply pending migrations for this context
                ctx.Database.Migrate();
            }
        });
    }
    private static async Task EnsureDatabaseIsReachable(string cs)
    {
        // Small retry loop to handle container warmup
        var attempt = 0;
        while (true)
        {
            try
            {
                await using var conn = new NpgsqlConnection(cs);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand("SELECT 1", conn);
                await cmd.ExecuteScalarAsync();
                return;
            }
            catch
            {
                attempt++;
                if (attempt > 10) throw;
                await Task.Delay(300);
            }
        }
    }
    public new async Task DisposeAsync() => await _pg.StopAsync();
}
