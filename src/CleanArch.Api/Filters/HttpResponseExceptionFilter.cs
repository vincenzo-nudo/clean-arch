

namespace CleanArch.Api.Filters;

/// <summary>
/// Global exception filter: maps known exceptions into consistent ProblemDetails
/// using static error classes (CommonErrors, IdentityErrors).
/// No localization, messages are in English only.
/// </summary>
public sealed class HttpResponseExceptionFilter : IExceptionFilter
{
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<HttpResponseExceptionFilter> _log;

    public HttpResponseExceptionFilter(
        IWebHostEnvironment env,
        IHttpContextAccessor http,
        ILogger<HttpResponseExceptionFilter> log)
    {
        _env = env;
        _http = http;
        _log = log;
    }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is null) return;

        var traceId = _http.HttpContext?.TraceIdentifier ?? Activity.Current?.Id ?? Guid.NewGuid().ToString();
        var ex = context.Exception;

        _log.LogError(ex, $"Unhandled exception. TraceId {traceId}");

        // 1) FluentValidation errors
        if (ex is FVValidationException fvex)
        {
            var errors = fvex.Errors
                .GroupBy(e => e.PropertyName ?? string.Empty)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(f => string.IsNullOrWhiteSpace(f.ErrorCode) ? "Validation_Failed" : f.ErrorCode)
                          .Distinct()
                          .ToArray());

            var body = new ValidationProblemDetails(errors)
            {
                Title = CommonErrors.ValidationFailedMessage,
                Status = StatusCodes.Status400BadRequest,
                Type = "about:blank"
            };
            body.Extensions["errorCode"] = "V400";
            body.Extensions["traceId"] = traceId;

            context.Result = new ObjectResult(body) { StatusCode = body.Status };
            context.ExceptionHandled = true;
            return;
        }

        // 2) DataAnnotations validation errors
        if (ex is DAValidationException daex)
        {
            var dict = new Dictionary<string, string[]>();
            var vr = daex.ValidationResult;

            if (vr != null)
            {
                var msg = string.IsNullOrWhiteSpace(vr.ErrorMessage) ? daex.Message : vr.ErrorMessage;
                var messages = new[] { msg };
                var members = vr.MemberNames?.ToArray();

                if (members != null && members.Length > 0)
                {
                    foreach (var m in members) dict[m] = messages;
                }
                else dict[string.Empty] = messages;
            }
            else dict[string.Empty] = new[] { daex.Message };

            var body = new ValidationProblemDetails(dict)
            {
                Title = CommonErrors.ValidationFailedMessage,
                Status = StatusCodes.Status400BadRequest,
                Type = "about:blank"
            };
            body.Extensions["errorCode"] = "V400";
            body.Extensions["traceId"] = traceId;

            context.Result = new ObjectResult(body) { StatusCode = body.Status };
            context.ExceptionHandled = true;
            return;
        }

        // 3) Domain/application errors wrapped in ApiException
        if (ex is ApiException api)
        {
            var status = (int)api.StatusCode;
            var errorCode = string.IsNullOrWhiteSpace(api.ErrorCode) ? "E400" : api.ErrorCode;
            var title = !string.IsNullOrWhiteSpace(api.Message)
                ? api.Message
                : CommonErrors.UnhandledExceptionMessage;

            var detail = _env.IsDevelopment() ? ex.Message : null;

            var body = new ProblemDetails
            {
                Title = title,
                Detail = detail,
                Status = status,
                Type = "about:blank"
            };
            body.Extensions["errorCode"] = errorCode;
            body.Extensions["traceId"] = traceId;

            context.Result = new ObjectResult(body) { StatusCode = status };
            context.ExceptionHandled = true;
            return;
        }

        // 4) Unauthorized access
        if (ex is UnauthorizedAccessException)
        {
            var body403 = new ProblemDetails
            {
                Title = CommonErrors.ForbiddenMessage,
                Status = StatusCodes.Status403Forbidden,
                Type = "about:blank",
                Detail = _env.IsDevelopment() ? ex.Message : null
            };
            body403.Extensions["errorCode"] = "S403";
            body403.Extensions["traceId"] = traceId;

            context.Result = new ObjectResult(body403) { StatusCode = body403.Status };
            context.ExceptionHandled = true;
            return;
        }

        // 5) Unhandled exception (500)
        var title500 = _env.IsProduction()
            ? CommonErrors.InternalServerErrorMessage
            : ex.Message;

        var body500 = new ProblemDetails
        {
            Title = title500,
            Detail = _env.IsDevelopment() ? ex.ToString() : null,
            Status = StatusCodes.Status500InternalServerError,
            Type = "about:blank"
        };
        body500.Extensions["errorCode"] = "E500";
        body500.Extensions["traceId"] = traceId;

        context.Result = new ObjectResult(body500) { StatusCode = body500.Status };
        context.ExceptionHandled = true;
    }
}
