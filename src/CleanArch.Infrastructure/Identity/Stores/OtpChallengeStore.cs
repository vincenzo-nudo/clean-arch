namespace CleanArch.Infrastructure.Identity.Stores;

public sealed class OtpChallengeStore(IdentityContext db) : IOtpChallengeStore
{
    public async Task RemoveActiveAsync(string email, OtpPurpose purpose, DateTime now, CancellationToken ct)
    {
        var old = await db.AspNetOtpChallenges
            .Where(x => x.Email == email && x.Purpose == purpose && x.ConsumedAt == null && x.ExpiresAt > now)
            .ToListAsync(ct);

        if (old.Count > 0)
        {
            db.AspNetOtpChallenges.RemoveRange(old);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task CreateAsync(OtpChallengeCreate m, CancellationToken ct)
    {
        var entity = new AspNetOtpChallenge
        {
            Id = m.Id,
            Purpose = m.Purpose,
            Email = m.Email,
            InvitationId = m.InvitationId,
            CodeHash = m.CodeHash,
            CodeSalt = m.CodeSalt,
            Attempts = m.Attempts,
            MaxAttempts = m.MaxAttempts,
            CreatedAt = m.CreatedAt,
            ExpiresAt = m.ExpiresAt,
            RequestedIp = m.RequestedIp,
            RequestedDeviceId = m.RequestedDeviceId
        };

        await db.AspNetOtpChallenges.AddAsync(entity, ct);
        await db.SaveChangesAsync(ct);
    }

    // <summary>
    /// Returns the active challenge by id if present, not expired and not consumed.
    /// </summary>
    public async Task<OtpChallengeActive?> GetActiveAsync(Guid challengeId, DateTime now, CancellationToken ct)
    {
        // Active means: not consumed and not expired
        var q = db.AspNetOtpChallenges
            .AsNoTracking()
            .Where(x => x.Id == challengeId &&
                        x.ConsumedAt == null &&
                        x.ExpiresAt > now);

        var row = await q
            .Select(x => new OtpChallengeActive(
                x.Id,
                x.Purpose,
                x.Email,
                x.InvitationId,
                x.CodeHash,
                x.CodeSalt,
                x.Attempts,
                x.MaxAttempts,
                x.ExpiresAt
            ))
            .FirstOrDefaultAsync(ct);

        return row;
    }

    /// <summary>
    /// Increments Attempts only if the challenge is still not consumed.
    /// Uses a single UPDATE statement for concurrency safety.
    /// </summary>
    public async Task IncrementAttemptAsync(Guid challengeId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // Do not increment if already consumed or expired
        await db.AspNetOtpChallenges
            .Where(x => x.Id == challengeId &&
                        x.ConsumedAt == null &&
                        x.ExpiresAt > now)
            .ExecuteUpdateAsync(updates =>
                updates.SetProperty(y => y.Attempts, y => y.Attempts + 1),
                ct);
    }

    /// <summary>
    /// Consumes the challenge by setting ConsumedAt and outcome.
    /// Returns true only when exactly one row was affected.
    /// </summary>
    public async Task<bool> ConsumeAsync(Guid challengeId, DateTime now, CancellationToken ct)
    {
        var affected = await db.AspNetOtpChallenges
            .Where(x => x.Id == challengeId && x.ConsumedAt == null)
            .ExecuteUpdateAsync(updates => updates
                .SetProperty(y => y.ConsumedAt, now),
                ct);

        return affected == 1;
    }
    /// <summary>
    /// Returns the latest active (not consumed, not expired) challenge for an email and purpose.
    /// </summary>
    public async Task<OtpChallengeActive?> GetLatestActiveAsync(string email, OtpPurpose purpose, DateTime now, CancellationToken ct)
    {
        // Assumes email is stored normalized. If not, normalize both sides consistently.
        var row = await db.AspNetOtpChallenges
            .AsNoTracking()
            .Where(x => x.Email == email &&
                        x.Purpose == purpose &&
                        x.ConsumedAt == null &&
                        x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new OtpChallengeActive(
                x.Id,
                x.Purpose,
                x.Email,
                x.InvitationId,
                x.CodeHash,
                x.CodeSalt,
                x.Attempts,
                x.MaxAttempts,
                x.ExpiresAt
            ))
            .FirstOrDefaultAsync(ct);

        return row;
    }

    /// <summary>
    /// Prunes expired or already consumed challenges in small batches.
    /// Returns the number of deleted rows.
    /// </summary>
    public async Task<int> PruneExpiredAsync(DateTime now, int maxRows, CancellationToken ct)
    {
        // Strategy: delete consumed first, then hard-expired, oldest first.
        var deleted = await db.AspNetOtpChallenges
            .Where(x => x.ConsumedAt != null || x.ExpiresAt <= now)
            .OrderBy(x => x.ExpiresAt)
            .Take(maxRows)
            .ExecuteDeleteAsync(ct);        

        return deleted;
    }
}
