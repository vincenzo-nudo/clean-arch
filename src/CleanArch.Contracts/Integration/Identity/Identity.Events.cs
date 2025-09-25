using CleanArch.Contracts.Commons;

namespace CleanArch.Contracts.Integration.Identity;

/// <summary>
/// Emitted after a user account has been created successfully.
/// Useful for analytics, audit, or provisioning flows.
/// </summary>
public sealed record UserRegistered(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string Language,
    DateTimeOffset OccurredOnUtc);

/// <summary>
/// Emitted when the system needs to send an email confirmation to the user.
/// Carries the confirmation token so a Notifications module can craft the link.
/// </summary>
public sealed record EmailConfirmationRequested(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string Token,
    string Language,
    DateTimeOffset OccurredOnUtc);

// integration event emitted when an OTP code must be emailed.
public sealed record OtpCodeIssued(
    Guid UserId,
    string Email,    
    string FirstName,
    string LastName,
    string Language,
    string Code,
    int TtlSeconds,
    Guid ChallengeId,
    OtpPurpose Purpose);