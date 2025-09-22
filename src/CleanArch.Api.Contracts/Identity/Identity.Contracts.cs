namespace CleanArch.Api.Contracts.Identity;

public static class IdentityContracts
{
    public sealed class SignupRequest
    {
        public string Email { get; set; } = default!;
        public string Password { get; set; } = default!;
        public string FirstName { get; set; } = default!;
        public string LastName { get; set; } = default!;
        public string Language { get; set; } = "it-IT";
    }

    public sealed class SignupResponse
    {
        public Guid Id { get; set; }
    }
}