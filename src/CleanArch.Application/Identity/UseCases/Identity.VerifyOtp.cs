using Microsoft.Extensions.Logging;

namespace CleanArch.Application.Identity;

public static class VerifyOtp
{
    // Command flowing from API to Application
    public sealed record Command(Guid ChallengeId, string Code) : ICommand<Result>;

    // Result flowing back to API
    public sealed record Result(
        bool Success,
        OtpPurpose Purpose,
        string? Message,
        Guid? ResetSessionId,
        int? ResetSessionExpiresInSeconds,
        Guid? InvitationId
    );

    // Mirror DTO constraints server-side for defense in depth
    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.ChallengeId).NotEmpty();
            RuleFor(x => x.Code)
                .NotEmpty()
                .Matches(@"^\d{4,8}$")
                .WithMessage("Code must be 4-8 numeric digits.");
        }
    }

    /// <summary>
    /// Handler verifies the OTP code against an active challenge and applies purpose-specific effects.
    /// Notes:
    /// - Constant-time compare via ShortCodeHasher to avoid timing attacks.
    /// - Store is the single source of truth for TTL and attempts; we rely on its active-only fetch.
    /// - We return 200 with Success=false for unknown or expired challenges to avoid ID enumeration.
    /// </summary>
    public sealed class Handler : IHandler<Command, Result>
    {
        private readonly IOtpChallengeStore _otp;
        private readonly IIdentityStore _identity;
        private readonly ILogger<Handler> _log;

        public Handler(IOtpChallengeStore otp, IIdentityStore identity, ILogger<Handler> log)
        {
            _otp = otp;
            _identity = identity;
            _log = log;
        }

        public async Task<Result> Handle(Command c, CancellationToken ct)
        {
            var nowUtc = DateTime.UtcNow;

            // 1) Load active challenge
            var challenge = await _otp.GetActiveAsync(c.ChallengeId, nowUtc, ct);
            if (challenge is null)
            {
                // Unknown or expired challenge
                return new Result(
                    Success: false,
                    Purpose: OtpPurpose.Signup, 
                    Message: "expired_or_invalid",
                    ResetSessionId: null,
                    ResetSessionExpiresInSeconds: null,
                    InvitationId: null
                );
            }

            // Recreate the same message with user input + stored context
            var message = $"{c.Code}|{challenge.Purpose}|{challenge.Email}".ToLowerInvariant();

            // Compose "salt:hash" from DB columns for the verifier
            var packed = $"{challenge.CodeSalt}:{challenge.CodeHash}";

            // Constant-time verify
            var isMatch = ShortCodeHasher.Verify(message, packed);

            if (!isMatch)
            {
                await _otp.IncrementAttemptAsync(challenge.Id, ct);

                return new Result(
                    Success: false,
                    Purpose: challenge.Purpose,
                    Message: "invalid_code",
                    ResetSessionId: null,
                    ResetSessionExpiresInSeconds: null,
                    InvitationId: null
                );
            }

            // 3) Consume the challenge on success
            await _otp.ConsumeAsync(challenge.Id, nowUtc, ct);
            var userId = await _identity.FindUserIdByEmailAsync(challenge.Email, ct);
            if (userId is null)
            {
                // Rare edge case: challenge exists but user no longer found.
                return new Result(
                    Success: false,
                    Purpose: challenge.Purpose,
                    Message: "user_not_found",
                    ResetSessionId: null,
                    ResetSessionExpiresInSeconds: null,
                    InvitationId: null
                );
            }

            // 4) Purpose-specific effects
            switch (challenge.Purpose)
            {
                case OtpPurpose.Signup:
                    {
                        // Confirm user's email without token flow
                        var ok = await _identity.MarkEmailConfirmedAsync(userId.Value, ct);
                        if (!ok)
                        {
                            _log.LogWarning("MarkEmailConfirmedAsync failed for UserId {UserId}", userId.Value);
                            // Still return success for OTP verification; UI can retry sign-in if needed
                        }

                        return new Result(
                            Success: true,
                            Purpose: challenge.Purpose,
                            Message: "email_confirmed",
                            ResetSessionId: null,
                            ResetSessionExpiresInSeconds: null,
                            InvitationId: null
                        );
                    }

                case OtpPurpose.PasswordReset:
                    {
                        throw new NotImplementedException(); 
                    }

                case OtpPurpose.Invite:
                    {
                        throw new NotImplementedException();
                    }

                default:
                    {
                        _log.LogInformation("OTP verified with unhandled purpose {Purpose} for Challenge {ChallengeId}", challenge.Purpose, challenge.Id);
                        return new Result(
                            Success: true,
                            Purpose: challenge.Purpose,
                            Message: "otp_verified",
                            ResetSessionId: null,
                            ResetSessionExpiresInSeconds: null,
                            InvitationId: null
                        );
                    }
            }
        }
    }
}