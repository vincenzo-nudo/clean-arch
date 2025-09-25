namespace CleanArch.Application.Identity;

public interface IOtpChallengeStore
{
    Task RemoveActiveAsync(string email, OtpPurpose purpose, DateTime now, CancellationToken ct);
    Task CreateAsync(OtpChallengeCreate model, CancellationToken ct);
    // <summary>
    /// Returns the active challenge by id if it exists, is not expired and not consumed yet.
    /// Returns null for unknown, expired or already consumed challenges.
    /// </summary>
    Task<OtpChallengeActive?> GetActiveAsync(Guid challengeId, DateTime now, CancellationToken ct);

    /// <summary>
    /// Increments the attempt counter for the given challenge id.
    /// No-op if the challenge is expired or already consumed.
    /// </summary>
    Task IncrementAttemptAsync(Guid challengeId, CancellationToken ct);

    /// <summary>
    /// Consumes the challenge with the provided outcome and sets the consumed timestamp.
    /// Returns false when the challenge cannot be consumed due to state or concurrency.
    /// </summary>
    Task<bool> ConsumeAsync(Guid challengeId, DateTime now, CancellationToken ct);

    /// <summary>
    /// Returns the latest active challenge for an email and purpose, if present.
    /// Useful to throttle resends and provide UX hints.
    /// </summary>
    Task<OtpChallengeActive?> GetLatestActiveAsync(string email, OtpPurpose purpose, DateTime now, CancellationToken ct);

    /// <summary>
    /// Prunes expired challenges in batches to keep storage small.
    /// Returns the number of affected rows.
    /// </summary>
    Task<int> PruneExpiredAsync(DateTime now, int maxRows, CancellationToken ct);
}
public sealed record OtpChallengeCreate(
   Guid Id,
   OtpPurpose Purpose,
   string Email,
   Guid? InvitationId,
   string CodeHash,
   string CodeSalt,
   int Attempts,
   int MaxAttempts,
   DateTime CreatedAt,
   DateTime ExpiresAt,
   string? RequestedIp,
   string? RequestedDeviceId);

// New read model used by the application layer for verification
public sealed record OtpChallengeActive(
    Guid Id,
    OtpPurpose Purpose,
    string Email,
    Guid? InvitationId,
    string CodeHash,
    string CodeSalt,
    int Attempts,
    int MaxAttempts,
    DateTime ExpiresAt
);