using CleanArch.Infrastructure.Identity.Persistence;
using CleanArch.Infrastructure.Notifications;

namespace CleanArch.Infrastructure.Identity.Outbox;

public sealed class IdentityOutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IdentityOutboxWorker> _log;

    private readonly Dictionary<string, Func<string, CancellationToken, Task<bool>>> _routes;

    public IdentityOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<IdentityOutboxWorker> log)
    {
        _scopeFactory = scopeFactory;
        _log = log;

        var typeEmailConfirm = typeof(EmailConfirmationRequested).FullName!;
        var typeUserRegistered = typeof(UserRegistered).FullName!;

        _routes = new(StringComparer.Ordinal)
        {
            [typeEmailConfirm] = Handle_EmailConfirmationRequestedAsync,
            [typeUserRegistered] = Handle_UserRegisteredAsync
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _log.LogInformation("IdentityOutboxWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // DB polling
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IdentityContext>();
                var now = DateTime.UtcNow;
                var lockId = Guid.NewGuid().ToString();

                var msg = await db.OutboxMessages
                    .Where(m => m.Status == OutboxStatus.Pending
                             && m.AvailableAtUtc <= now
                             && (m.LockedUntilUtc == null || m.LockedUntilUtc < now))
                    .OrderBy(m => m.AvailableAtUtc)
                    .FirstOrDefaultAsync(stoppingToken);

                if (msg is null)
                {
                    await Task.Delay(500, stoppingToken);
                    continue;
                }

                // claim
                msg.Status = OutboxStatus.Processing;
                msg.LockId = lockId;
                msg.LockedUntilUtc = now.AddSeconds(30);
                await db.SaveChangesAsync(stoppingToken);

                var envDb = new OutboxEnvelope(msg.Id, msg.Type, msg.Version, msg.Payload, msg.OccurredOnUtc);
                var ok = await ProcessEnvelopeCoreAsync(envDb, stoppingToken);

                if (ok)
                {
                    msg.Status = OutboxStatus.Processed;
                    msg.ProcessedAtUtc = DateTime.UtcNow;
                    msg.LockId = null;
                    msg.LockedUntilUtc = null;
                    msg.Error = null;
                    await db.SaveChangesAsync(stoppingToken);
                }
                else
                {
                    msg.Attempts += 1;
                    msg.Status = OutboxStatus.Pending;
                    msg.LockId = null;
                    msg.LockedUntilUtc = null;

                    // exponential backoff up to 5 minutes
                    var secs = Math.Min(300, Math.Pow(2, msg.Attempts));
                    msg.AvailableAtUtc = DateTime.UtcNow.AddSeconds(secs);

                    await db.SaveChangesAsync(stoppingToken);
                }

                await Task.Delay(500, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                _log.LogError(ex, "IdentityOutboxWorker loop error.");
                await Task.Delay(1000, stoppingToken);
            }
        }

        _log.LogInformation("IdentityOutboxWorker stopped.");
    }

    private Task<bool> ProcessEnvelopeCoreAsync(OutboxEnvelope env, CancellationToken ct)
    {
        // Route by CLR type name stored in the outbox row.
        if (_routes.TryGetValue(env.Type, out var handler))
            return handler(env.Payload, ct);

        // Unknown type: swallow with warning (or return false to retry)
        _log.LogWarning("Unknown integration event type: {Type}. Marking processed.", env.Type);
        return Task.FromResult(true);
    }
    private async Task<bool> Handle_EmailConfirmationRequestedAsync(string payload, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmailConfirmationRequested>(payload)!;

        using var scope = _scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        _log.LogInformation("try send confirmation email to {Email} (lang={Lang})", evt.Email, evt.Language);

        bool result = await emailService.SendRegisterConfirmationAsync(new EmailParameters
        {
            Email = evt.Email,
            Language = evt.Language,
            FirstName = evt.FirstName,
            LastName = evt.LastName,
            Token = evt.Token
        });

        _log.LogInformation("send confirmation email to {Email} (lang={Lang}) (result={result})", evt.Email, evt.Language, result);
        return result;
    }

    private Task<bool> Handle_UserRegisteredAsync(string payload, CancellationToken ct)
    {
        // Currently a no-op; deserialize only if/when you need fields
        // var evt = JsonSerializer.Deserialize<UserRegistered>(payload)!;
        return Task.FromResult(true);
    }
}