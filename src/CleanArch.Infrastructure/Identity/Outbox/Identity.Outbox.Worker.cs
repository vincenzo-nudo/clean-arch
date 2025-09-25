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
        var typeOtpCodeIssued = typeof(OtpCodeIssued).FullName!;
        var typeUserRegistered = typeof(UserRegistered).FullName!;

        _routes = new(StringComparer.Ordinal)
        {
            [typeEmailConfirm] = Handle_EmailConfirmationRequestedAsync,
            [typeUserRegistered] = Handle_UserRegisteredAsync,
            [typeOtpCodeIssued] = Handle_OtpIssuedAsync
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _log.LogInformation("Outbox worker started: {Worker}", nameof(IdentityOutboxWorker));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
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

                // Claim the message for processing
                msg.Status = OutboxStatus.Processing;
                msg.LockId = lockId;
                msg.LockedUntilUtc = now.AddSeconds(30);
                await db.SaveChangesAsync(stoppingToken);

                _log.LogInformation(
                    "Claimed outbox message {MessageId} ({Type}) lock={LockId} attempts={Attempts}",
                    msg.Id, msg.Type, lockId, msg.Attempts);

                var sw = Stopwatch.StartNew();

                var envDb = new OutboxEnvelope(msg.Id, msg.Type, msg.Version, msg.Payload, msg.OccurredOnUtc);
                var ok = await ProcessEnvelopeCoreAsync(envDb, stoppingToken);

                sw.Stop();

                if (ok)
                {
                    msg.Status = OutboxStatus.Processed;
                    msg.ProcessedAtUtc = DateTime.UtcNow;
                    msg.LockId = null;
                    msg.LockedUntilUtc = null;
                    msg.Error = null;
                    await db.SaveChangesAsync(stoppingToken);

                    _log.LogInformation(
                        "Processed outbox message {MessageId} ({Type}) in {ElapsedMs}ms",
                        msg.Id, msg.Type, sw.ElapsedMilliseconds);
                }
                else
                {
                    msg.Attempts += 1;
                    msg.Status = OutboxStatus.Pending;
                    msg.LockId = null;
                    msg.LockedUntilUtc = null;

                    // Exponential backoff up to 5 minutes
                    var secs = (int)Math.Min(300, Math.Pow(2, msg.Attempts));
                    msg.AvailableAtUtc = DateTime.UtcNow.AddSeconds(secs);
                    await db.SaveChangesAsync(stoppingToken);

                    _log.LogWarning(
                        "Requeued outbox message {MessageId} ({Type}) with backoff={BackoffSeconds}s (attempts={Attempts})",
                        msg.Id, msg.Type, secs, msg.Attempts);
                }

                await Task.Delay(250, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                _log.LogError(ex, "Outbox worker loop error.");
                await Task.Delay(1000, stoppingToken);
            }
        }

        _log.LogInformation("Outbox worker stopped: {Worker}", nameof(IdentityOutboxWorker));
    }

    // Routes based on the CLR type name stored in the outbox row.
    private Task<bool> ProcessEnvelopeCoreAsync(OutboxEnvelope env, CancellationToken ct)
    {
        if (_routes.TryGetValue(env.Type, out var handler))
        {
            _log.LogDebug("Routing outbox message {MessageId} to handler for {Type}", env.Id, env.Type);
            return handler(env.Payload, ct);
        }

        _log.LogWarning("Unknown integration event type: {Type}. Marking processed.", env.Type);
        return Task.FromResult(true);
    }

    private async Task<bool> Handle_EmailConfirmationRequestedAsync(string payload, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmailConfirmationRequested>(payload)!;

        using var scope = _scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        _log.LogInformation(
            "Sending sign-up confirmation email to {Email} lang={Lang}",
            evt.Email, evt.Language);

        var result = await emailService.SendRegisterConfirmationAsync(new EmailParameters
        {
            Email = evt.Email,
            Language = evt.Language,
            FirstName = evt.FirstName,
            LastName = evt.LastName,
            Token = evt.Token
        });

        if (result)
            _log.LogInformation("Sign-up confirmation email dispatched to {Email}", evt.Email);
        else
            _log.LogWarning("Sign-up confirmation email dispatch returned false for {Email}", evt.Email);

        return result;
    }

    private async Task<bool> Handle_OtpIssuedAsync(string payload, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<OtpCodeIssued>(payload)!;
        var minutes = Math.Max(1, evt.TtlSeconds / 60);

        using var scope = _scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        _log.LogInformation(
            "Sending OTP email to {Email} lang={Lang} ttl={TtlMinutes}m",
            evt.Email, evt.Language, minutes);

        var result = await emailService.SendEmailVerificationCodeAsync(new EmailVerificationCodeParameters
        {
            Email = evt.Email,
            Language = evt.Language,
            FirstName = evt.FirstName,
            LastName = evt.LastName,
            VerificationCode = evt.Code
        });

        if (result)
            _log.LogInformation("OTP email dispatched to {Email}", evt.Email);
        else
            _log.LogWarning("OTP email dispatch returned false for {Email}", evt.Email);

        return result;
    }

    private Task<bool> Handle_UserRegisteredAsync(string payload, CancellationToken ct)
    {
        // Currently a no-op; log at debug level for traceability.
        _log.LogDebug("UserRegistered event received (no-op).");
        return Task.FromResult(true);
    }
}
