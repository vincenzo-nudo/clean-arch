namespace CleanArch.Application.Identity;

public static class RegisterUser
{
    // Request from API mapping
    public sealed record Command(
        string Email,
        string Password,
        string FirstName,
        string LastName,
        string Language) : ICommand<Result>, IProducesMessages
    {
        private readonly List<object> _messages = new();
        public void Enqueue(object msg) => _messages.Add(msg);
        public IEnumerable<object> DequeueMessages() { var m = _messages.ToArray(); _messages.Clear(); return m; }
    }

    // Minimal response for Created(...)
    public sealed record Result(Guid UserId);

    // Handler: create identity user, generate email confirm token, enqueue integration events
    public sealed class Handler(IIdentityStore identity) : IHandler<Command, Result>
    {
        public async Task<Result> Handle(Command c, CancellationToken ct)
        {
            // 1) create identity account
            var userId = await identity.CreateAsync(c.Email, c.Password, c.FirstName, c.LastName, c.Language, ct);

            // 2) generate confirmation token
            var token = await identity.GenerateEmailConfirmationTokenAsync(userId, ct);

            // 3) Enqueue integration events (captured by OutboxBehavior)
            c.Enqueue(new UserRegistered(
               UserId: userId,
               Email: c.Email,
               FirstName: c.FirstName,
               LastName: c.LastName,
               Language: c.Language,
               OccurredOnUtc: DateTime.UtcNow));

            c.Enqueue(new EmailConfirmationRequested(
                UserId: userId,
                Email: c.Email,
                FirstName: c.FirstName,
                LastName: c.LastName,
                Token: token,
                Language: c.Language,
                OccurredOnUtc: DateTime.UtcNow));

            // Single source of truth: return the new id
            return new Result(userId);
        }
    }

    // FluentValidation rules -> only error codes (no localized messages)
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
