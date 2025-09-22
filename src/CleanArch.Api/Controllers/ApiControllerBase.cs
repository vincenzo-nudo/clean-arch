namespace CleanArch.Api.Controllers;

public class ApiControllerBase : ControllerBase
{
    protected readonly IHttpContextAccessor _accessor;
    public ApiControllerBase(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    protected string GetUserId()
    {
        string? userId = _accessor.HttpContext?.User?.FindFirst("uid")?.Value;
        if (string.IsNullOrEmpty(userId))
            throw new ApiException(System.Net.HttpStatusCode.BadRequest, "I401", "Unauthorized");

        return userId;
    }
    protected Guid GetCompanyId()
    {
        string? companyId = _accessor.HttpContext?.User?.FindFirst("cid")?.Value;
        if (string.IsNullOrEmpty(companyId))
            throw new ApiException(System.Net.HttpStatusCode.BadRequest, "I401", "Unauthorized");

        return Guid.Parse(companyId);
    }

}