namespace CleanArch.Infrastructure.Options;

public class DbOptions
{
    public DatabaseType DatabaseType { get; init; } = DatabaseType.PostgreSql;
    public string? ConnectionString { get; init; }
}
