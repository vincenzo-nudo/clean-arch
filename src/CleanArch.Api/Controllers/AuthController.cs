using Swashbuckle.AspNetCore.Annotations;

namespace CleanArch.Api.Controllers;

[ApiVersion("1")]
[Route("v{version:apiVersion}/[controller]")]
[ApiController]
public sealed class AuthController : ApiControllerBase
{
    private readonly IUseCaseBus _bus;
    public AuthController(IUseCaseBus bus, IHttpContextAccessor accessor) : base(accessor) => _bus = bus;

    /// <summary>Registers a new user and sends an email confirmation token.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(SignupResponse))]
    public async Task<IActionResult> Register(
        [FromHeader(Name = "X-Signup-Flow")]
        [SwaggerParameter(
            Description = "Specifies the user registration flow. Accepted values: 'otp' (register with a one-time passcode) or 'link' (register via email confirmation link). If not provided, the server will use its default signup method."
        )]
        string? flow,
        [FromHeader(Name = "X-Device-Id")]
        [SwaggerParameter(Description = "A unique identifier for the user's device. If absent, a new device ID will be generated.")]
        string? deviceId,
        [FromBody] SignupRequest request,
        CancellationToken ct = default)
    {
        var command = new RegisterUser.Command(
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            request.Language,
            flow ?? "link",
            deviceId ?? Guid.NewGuid().ToString());

        var result = await _bus.Send(command, ct);

        SignupResponse response = default!;
        if (flow == "link")
            response = new SignupResponse { Id = result.UserId, NextAction = null };
        else // otp
            response = new SignupResponse
            {
                Id = result.UserId,
                NextAction = new()
                {
                    ChallengeId = result.Next?.ChallengeId,
                    ExpiresInSeconds = result.Next?.ExpiresInSeconds,
                    Type = "otp"
                }
            };

        return Created(string.Empty, response);
    }


    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(OtpVerifyResponse))]
    [AllowAnonymous]
    [HttpPost("otp/verify")]
    public async Task<ActionResult> VerifyOtp([FromBody] OtpVerifyRequestDto request, CancellationToken ct = default)
    {
        var result = await _bus.Send(new VerifyOtp.Command(request.ChallengeId, request.Code), ct);
        return Ok(result);
    }
}