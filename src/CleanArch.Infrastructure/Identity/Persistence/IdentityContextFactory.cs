using Microsoft.EntityFrameworkCore.Design;

namespace CleanArch.Infrastructure.Identity.Persistence;

public class IdentityContextFactory : IDesignTimeDbContextFactory<IdentityContext>
{
    public IdentityContext CreateDbContext(string[] args)
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{env}.json", optional: true)
            .AddUserSecrets<IdentityContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var cs = configuration.GetSection("DbOptions:ConnectionString").Value
                 ?? throw new InvalidOperationException("Missing DbOptions:ConnectionString");

        var options = new DbContextOptionsBuilder<IdentityContext>()
            .UseNpgsql(cs)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new IdentityContext(options);
    }
}
