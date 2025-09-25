namespace CleanArch.Application.Identity;

public interface IIdentityStore
{
    // Creates a new identity user and returns its Guid id.
    Task<Guid> CreateAsync(string email, string password, string firstName, string lastName, string language, CancellationToken ct);

    // Generates an email confirmation token for the given user id.
    Task<string> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken ct);

    // Find user id by email (returns null if not found)
    Task<Guid?> FindUserIdByEmailAsync(string email, CancellationToken ct);

    // Confirm email by user id (token-less for OTP flow)
    Task<bool> MarkEmailConfirmedAsync(Guid userId, CancellationToken ct);

    

}

