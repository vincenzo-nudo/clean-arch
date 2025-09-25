namespace CleanArch.Infrastructure.Identity.Persistence;

// ==========================================================
// Project: CleanArch.Infrastructure
// File:    IdentityContext + Identity entities (GUID-based)
// Layer:   Infrastructure → Identity
// Notes:
// - ApplicationUser uses Guid keys (IdentityUser<Guid>).
// - All FKs to ApplicationUser are Guid.
// - Invitation/OTP also use Guid where appropriate.
// - Keep enums (OtpPurpose, MfaProvider) here or move to SharedKernel.
// ==========================================================


public class ApplicationUser : IdentityUser<Guid>
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string Language { get; set; } = "en-US";
    public bool PasswordState { get; set; }
    public bool MustChangePassword { get; set; }
    public byte[]? Avatar { get; set; }
    public string? AvatarFileType { get; set; }
    public bool Status { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public List<AspNetUserRefreshToken> RefreshTokens { get; set; } = new();
    public List<AspNetUserMfaRequest> MfaRequests { get; set; } = new();
    public List<AspNetUserInvitation> Invitations { get; set; } = new();
}

/// <summary>
/// Refresh token persisted per user with rotation fields.
/// </summary>
public class AspNetUserRefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ApplicationUserId { get; set; }                   // FK → ApplicationUser.Id (Guid)
    public ApplicationUser ApplicationUser { get; set; } = default!;

    public string Refresh { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpireAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedBy { get; set; }
    public string? CreatedByIp { get; set; }
    public string? RevokedByIp { get; set; }

    public bool IsActive => RevokedAt == null && ExpireAt > DateTime.UtcNow;
}

/// <summary>
/// MFA one-time verification request. Stores hashed code and attempts.
/// </summary>
public class AspNetUserMfaRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ApplicationUserId { get; set; }                   // FK → ApplicationUser.Id (Guid)
    public ApplicationUser ApplicationUser { get; set; } = default!;

    public string RequestToken { get; set; } = default!;
    public string VerificationCodeHash { get; set; } = default!;
    public MfaProvider ProviderType { get; set; } = MfaProvider.Email;

    public int Attempts { get; set; } = 0;
    public int MaxAttempts { get; set; } = 5;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(10);
}

public class AspNetUserInvitation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ApplicationUserId { get; set; }                 // FK → ApplicationUser.Id (Guid)
    public ApplicationUser ApplicationUser { get; set; } = default!;

    public Guid InvitingCompanyId { get; set; }                 // use Guid if your companies are Guid
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public string? Notes { get; set; }

    public string Email { get; set; } = default!;
    public string Token { get; set; } = default!;
    public string Role { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpireAt { get; set; }
}

public class AspNetOtpChallenge
{
    public Guid Id { get; set; }                 // challenge id
    public OtpPurpose Purpose { get; set; }

    public string Email { get; set; } = default!;

    // FK to invitation when Purpose == Invite (nullable)
    public Guid? InvitationId { get; set; }
    public AspNetUserInvitation? Invitation { get; set; }

    public string CodeHash { get; set; } = default!;
    public string CodeSalt { get; set; } = default!;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }    

    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 5;

    public string? RequestedIp { get; set; }
    public string? RequestedDeviceId { get; set; }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = default!;
    public short Version { get; set; } = 1;
    public string Payload { get; set; } = default!;
    public DateTime OccurredOnUtc { get; set; }      // UTC
    public DateTime AvailableAtUtc { get; set; }     // UTC (for backoff)
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending; 
    public int Attempts { get; set; }
    public string? Error { get; set; }
    public string? LockId { get; set; }
    public DateTime? LockedUntilUtc { get; set; }    // UTC
    public DateTime? ProcessedAtUtc { get; set; }    // UTC
}
