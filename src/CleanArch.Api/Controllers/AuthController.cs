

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
    public async Task<IActionResult> Register([FromBody] SignupRequest request, CancellationToken ct)
    {
        var result = await _bus.Send(new RegisterUser.Command(
            request.Email, request.Password, request.FirstName, request.LastName, request.Language), ct);

        return Created(string.Empty, new SignupResponse { Id = result.UserId });
    }
}