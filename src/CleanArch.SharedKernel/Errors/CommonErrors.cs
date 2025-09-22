// Layer: Application | Module: Abstractions
// Purpose: Small, transport-agnostic contracts to request work (commands/queries)
// and run it through a pipeline (behaviors) before reaching the handler.

using System.Net;

namespace CleanArch.SharedKernel.Errors;

/// <summary>
/// Common, non-localized messages and helpers for generic errors.
/// Keep server messages in English; clients can map ErrorCode -> localized text if needed.
/// </summary>
public static class CommonErrors
{
    // Reusable message constants
    public const string ValidationFailedMessage = "Validation failed.";
    public const string InternalServerErrorMessage = "Internal server error.";
    public const string UnhandledExceptionMessage = "Unhandled exception.";
    public const string ForbiddenMessage = "Forbidden.";

    // Factory helpers returning ApiException with stable short codes

    /// <summary>400 Validation failed.</summary>
    public static ApiException ValidationFailed() =>
        new(HttpStatusCode.BadRequest, "V400", ValidationFailedMessage);

    /// <summary>403 Forbidden.</summary>
    public static ApiException Forbidden() =>
        new(HttpStatusCode.Forbidden, "S403", ForbiddenMessage);

    /// <summary>500 Internal server error.</summary>
    public static ApiException InternalServerError() =>
        new(HttpStatusCode.InternalServerError, "E500", InternalServerErrorMessage);

    /// <summary>500 Unhandled exception.</summary>
    public static ApiException UnhandledException() =>
        new(HttpStatusCode.InternalServerError, "E500", UnhandledExceptionMessage);
}
