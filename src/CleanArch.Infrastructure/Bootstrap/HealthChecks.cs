using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace CleanArch.Infrastructure.Bootstrap;

// Checks PostgreSQL connectivity by opening a short-lived connection and executing SELECT 1
public sealed class PostgresHealthCheck : IHealthCheck
{
    private readonly IOptions<DbOptions> _db;

    public PostgresHealthCheck(IOptions<DbOptions> db) => _db = db;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_db.Value.ConnectionString);
            await conn.OpenAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand("SELECT 1", conn);
            await cmd.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy("PostgreSQL reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("PostgreSQL not reachable", ex);
        }
    }
}

// Checks SMTP by opening a TCP socket to the configured server:port with a short timeout
public sealed class SmtpHealthCheck : IHealthCheck
{
    private readonly IOptions<EmailOptions> _email;

    public SmtpHealthCheck(IOptions<EmailOptions> email) => _email = email;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var tcp = new TcpClient();
            var connectTask = tcp.ConnectAsync(_email.Value.EmailServer, _email.Value.EmailPort);
            var completed = await Task.WhenAny(connectTask, Task.Delay(TimeSpan.FromSeconds(2), cancellationToken));
            if (completed != connectTask || !tcp.Connected)
                return HealthCheckResult.Unhealthy("SMTP connect timeout");
            return HealthCheckResult.Healthy("SMTP reachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SMTP not reachable", ex);
        }
    }
}