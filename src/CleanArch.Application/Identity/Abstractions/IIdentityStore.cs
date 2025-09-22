namespace CleanArch.Application.Identity.Abstractions;

public interface IIdentityStore
{
    // Creates a new identity user and returns its Guid id.
    Task<Guid> CreateAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string language,
        CancellationToken ct);

    // Generates an email confirmation token for the given user id.
    Task<string> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken ct);
}
