using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace CleanArch.Application.Identity;
public static class RegisterUser
{
    // Request from API mapping
    public sealed record Command(
        string Email,
        string Password,
        string FirstName,
        string LastName,
        string Language,
        string PreferredSignupFlow,
        string DeviceId) : ICommand<Result>, IProducesMessages
    {
        private readonly List<object> _messages = new();
        public void Enqueue(object msg) => _messages.Add(msg);
        public IEnumerable<object> DequeueMessages() { var m = _messages.ToArray(); _messages.Clear(); return m; }
    }

    // Minimal response for Created(...)
    public sealed record Result(Guid UserId, NextAction? Next);
    public sealed record NextAction(
    string Type,                 // "otp" | "link"
    Guid? ChallengeId,           // present only for "otp"
    int? ExpiresInSeconds        // present only for "otp"
);

    // Handler: create identity user, generate email confirm token, enqueue integration events
    public sealed class Handler(
        IIdentityStore identity,
        IOtpChallengeStore otpStore,
        IOptions<SignupOtpOptions> otpOptions,
        IHttpContextAccessor http,
        IdentityMetrics metrics
        ) : IHandler<Command, Result>
    {
        public async Task<Result> Handle(Command cmd, CancellationToken ct)
        {
            Guid userId = default!;
            NextAction? next = default;
            using var act = AppTracing.Start("auth.register");
            var sw = Stopwatch.StartNew();

            try
            {

                act?.SetTag("signup.flow", cmd.PreferredSignupFlow.ToString().ToLowerInvariant());
                act?.SetTag("user.email_hash", cmd.Email.GetHashCode());

                // 1) create identity account
                userId = await identity.CreateAsync(cmd.Email, cmd.Password, cmd.FirstName, cmd.LastName, cmd.Language, ct);

                metrics.AddSignupAttempt("success", cmd.PreferredSignupFlow.ToString().ToLowerInvariant());
                metrics.ObserveSignupDuration(sw.Elapsed.TotalMilliseconds, cmd.PreferredSignupFlow.ToString().ToLowerInvariant());

                act?.SetTag("result", "success");
                act?.SetTag("user.id", userId);


                cmd.Enqueue(new UserRegistered(
                    UserId: userId,
                    Email: cmd.Email,
                    FirstName: cmd.FirstName,
                    LastName: cmd.LastName,
                    Language: cmd.Language,
                    OccurredOnUtc: DateTime.UtcNow));

                // 2) Decide flow: prefer header/command hint if provided; else default to EmailLink or OTP (up to you).
                var flow = (cmd.PreferredSignupFlow ?? "link").ToLowerInvariant();
                if (flow == "otp")
                {
                    // ==== OTP branch ====
                    var now = DateTime.UtcNow;
                    var ttl = TimeSpan.FromMinutes(Math.Max(1, otpOptions.Value.OtpWindowMinutes));
                    var expires = now.Add(ttl);

                    // Remove any active challenges for signup
                    await otpStore.RemoveActiveAsync(cmd.Email, OtpPurpose.Signup, now, ct);
                    var code = StringExtensions.GenerateRandomKey(otpOptions.Value.OtpCodeDigits);
                    // Bind OTP to context(purpose + email).No external salt.
                    var message = $"{code}|{OtpPurpose.Signup}|{cmd.Email}".ToLowerInvariant();

                    // Hasher generates its own random salt and returns "salt:hash"
                    var packed = ShortCodeHasher.Hash(message);
                    var parts = packed.Split(':'); // [0]=saltBase64, [1]=hashBase64

                    var challengeId = Guid.NewGuid();
                    var ip = http.HttpContext?.Connection?.RemoteIpAddress?.ToString();

                    await otpStore.CreateAsync(new OtpChallengeCreate(
                        Id: challengeId,
                        Purpose: OtpPurpose.Signup,
                        Email: cmd.Email,
                        InvitationId: null,
                        CodeHash: parts[1],
                        CodeSalt: parts[0],
                        Attempts: 0,
                        MaxAttempts: Math.Max(1, otpOptions.Value.OtpMaxAttempts),
                        CreatedAt: now,
                        ExpiresAt: expires,
                        RequestedIp: ip,
                        RequestedDeviceId: cmd.DeviceId), ct);

                    // Publish integration event with plaintext code for email body
                    cmd.Enqueue(new OtpCodeIssued(
                        UserId: userId,
                        FirstName: cmd.FirstName,
                        LastName: cmd.LastName,
                        Email: cmd.Email,
                        Language: cmd.Language,
                        Code: code,
                        TtlSeconds: (int)ttl.TotalSeconds,
                        ChallengeId: challengeId,
                        Purpose: OtpPurpose.Signup));

                    next = new NextAction(
                        Type: "otp",
                        ChallengeId: challengeId,
                        ExpiresInSeconds: (int)ttl.TotalSeconds
                    );
                }
                else
                {
                    // 2) generate confirmation token
                    var token = await identity.GenerateEmailConfirmationTokenAsync(userId, ct);

                    cmd.Enqueue(new EmailConfirmationRequested(
                        UserId: userId,
                        Email: cmd.Email,
                        FirstName: cmd.FirstName,
                        LastName: cmd.LastName,
                        Token: token,
                        Language: cmd.Language,
                        OccurredOnUtc: DateTime.UtcNow));
                }
            }
            catch
            {
                metrics.AddSignupAttempt("failure", cmd.PreferredSignupFlow.ToString().ToLowerInvariant());
                metrics.ObserveSignupDuration(sw.Elapsed.TotalMilliseconds, cmd.PreferredSignupFlow.ToString().ToLowerInvariant());

                act?.SetStatus(ActivityStatusCode.Error);
                act?.SetTag("result", "failure");
                throw;
            }


            return new Result(userId, next);
        }
    }

    public sealed class CommandValidator : AbstractValidator<Command>
    {
        public CommandValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithErrorCode("Email_Required")
                .EmailAddress().WithErrorCode("Email_Invalid");

            RuleFor(x => x.Password)
                .NotEmpty().WithErrorCode("Password_Required")
                .MinimumLength(8).WithErrorCode("Password_TooShort");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithErrorCode("FirstName_Required");

            RuleFor(x => x.LastName)
                .NotEmpty().WithErrorCode("LastName_Required");

            RuleFor(x => x.Language)
                .NotEmpty().WithErrorCode("Language_Required");
        }
    }
}