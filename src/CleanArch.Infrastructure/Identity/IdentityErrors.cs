// Layer: Application | Module: Abstractions
// Purpose: Small, transport-agnostic contracts to request work (commands/queries)
// and run it through a pipeline (behaviors) before reaching the handler.

using CleanArch.SharedKernel.Errors;
using System.Net;

namespace CleanArch.Infrastructure.Identity;

/// <summary>
/// Identity-related errors (non localized, English only).
/// Each method returns an ApiException with HttpStatusCode, stable error code, and English message.
/// </summary>
public static class IdentityErrors
{
    // =========================
    // User related (U4xx)
    // =========================
    public static ApiException UserNotFound(string userId) =>
        new(HttpStatusCode.NotFound, "U404", $"User '{userId}' not found.");

    public static ApiException UserCreationFailed(string message) =>
        new(HttpStatusCode.BadRequest, "U408", $"User creation failed: {message}");

    // =========================
    // Auth related (A4xx)
    // =========================
    public static ApiException InvalidUsernameOrPassword() =>
        new(HttpStatusCode.BadRequest, "A401", "Invalid username or password.");

    public static ApiException EmailNotConfirmed() =>
        new(HttpStatusCode.BadRequest, "A402", "Email address is not confirmed.");

    // =========================
    // Email related (E4xx)
    // =========================
    public static ApiException EmailAlreadyExists(string email) =>
        new(HttpStatusCode.BadRequest, "E405", $"Email '{email}' already exists.");

    public static ApiException EmailAlreadyExistsNotConfirmed(string email) =>
        new(HttpStatusCode.BadRequest, "E406", $"Email '{email}' already exists but is not confirmed.");

    public static ApiException EmailInvalid(string value) =>
        new(HttpStatusCode.BadRequest, "E407", $"Email '{value}' is not valid.");

    public static ApiException EmailRequired() =>
        new(HttpStatusCode.BadRequest, "E408", "Email is required.");

    // =========================
    // Password related (P4xx)
    // =========================
    public static ApiException PasswordResetFailed(string reason) =>
        new(HttpStatusCode.BadRequest, "P401", $"Password reset failed: {reason}");

    public static ApiException PasswordRequired() =>
        new(HttpStatusCode.BadRequest, "P402", "Password is required.");

    public static ApiException PasswordTooShort(int minLength) =>
        new(HttpStatusCode.BadRequest, "P403", $"Password must be at least {minLength} characters.");

    // =========================
    // Profile fields
    // =========================
    public static ApiException FirstNameRequired() =>
        new(HttpStatusCode.BadRequest, "F401", "First name is required.");

    public static ApiException LastNameRequired() =>
        new(HttpStatusCode.BadRequest, "F402", "Last name is required.");

    public static ApiException LanguageRequired() =>
        new(HttpStatusCode.BadRequest, "L401", "Language is required.");

    // =========================
    // Invite related (INV4xx)
    // =========================
    public static ApiException InviteNotFound() =>
        new(HttpStatusCode.NotFound, "INV404", "Invitation not found.");

    public static ApiException InviteNotFoundOrExpired() =>
        new(HttpStatusCode.BadRequest, "INV405", "Invitation not found or expired.");

    public static ApiException InviteInvalidCompany() =>
        new(HttpStatusCode.BadRequest, "INV406", "Invalid company in invitation.");
}