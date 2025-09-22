using System.Net;

namespace CleanArch.SharedKernel.Errors;

public sealed class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string ErrorCode { get; }          // es. "U406"
    public string ResourceKey { get; }        // es. "Errors.Identity.EmailAlreadyExistsNotConfirmed"
    public object[] Args { get; }             // es. email, userId ecc

    public ApiException(HttpStatusCode status, string errorCode, string resourceKey, params object[] args)
        : base(resourceKey)
    {
        StatusCode = status;
        ErrorCode = errorCode;
        ResourceKey = resourceKey;
        Args = args ?? Array.Empty<object>();
    }
}