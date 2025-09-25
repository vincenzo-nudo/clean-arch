using CleanArch.Contracts.Commons;
using System.ComponentModel.DataAnnotations;

namespace CleanArch.Api.Contracts.Identity;

public static class IdentityContracts
{
    public sealed class SignupRequest
    {
        [Required]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }

        [Required]
        public required string FirstName { get; set; }

        [Required]
        public required string LastName { get; set; }

        public string Language { get; set; } = "it-IT";
    }

    public sealed class SignupResponse
    {
        public Guid Id { get; set; }
        public NextAction? NextAction { get; set; }
    }
    public sealed class NextAction
    {
        public string? Type { get; set; }
        public Guid? ChallengeId { get; set; }
        public int? ExpiresInSeconds { get; set; }
    }

    /// <summary>
    /// Verify an OTP code for a given challenge id.
    /// </summary>
    public sealed class OtpVerifyRequestDto
    {
        [Required]
        public Guid ChallengeId { get; set; }

        [Required]
        [StringLength(8, MinimumLength = 4)]
        [RegularExpression(@"^\d{4,8}$", ErrorMessage = "Code must be 4-8 numeric digits.")]
        public string Code { get; set; } = default!;
    }

    // <summary>
    /// Result of verifying an OTP. For PasswordReset, a short-lived reset session is returned.
    /// </summary>
    public sealed class OtpVerifyResponse
    {
        public bool Success { get; set; }
        public OtpPurpose Purpose { get; set; }

        // For signup/invite this is usually enough; client can navigate based on Purpose/Success.
        public string? Message { get; set; }

        // For PasswordReset only:
        public Guid? ResetSessionId { get; set; }
        public int? ResetSessionExpiresInSeconds { get; set; }

        // For Invite only (optional context echo):
        public string? InviteId { get; set; }
    }

    /// <summary>
    /// Represents the input data for initiating a password reset request.  
    /// This model contains the email address to which the password reset email will be sent.
    /// </summary>
    public sealed class ForgotPasswordRequest
    {
        /// <summary>
        /// The email address associated with the user's account.  
        /// This field is required and must be in a valid email format.
        /// </summary>
        [Required]
        public string Email { get; set; } = default!;
    }

}