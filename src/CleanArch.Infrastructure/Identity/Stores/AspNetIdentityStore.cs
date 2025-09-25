namespace CleanArch.Infrastructure.Identity.Stores;

public sealed class AspNetIdentityStore(UserManager<ApplicationUser> userManager) : IIdentityStore
{
    public async Task<Guid> CreateAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string language,
        CancellationToken ct)
    {
        // Enforce uniqueness (quick check to return a domain-friendly error early)
        var existing = await userManager.Users.AsNoTracking()
            .AnyAsync(u => u.Email != null && u.Email == email, ct);
        if (existing)
            throw IdentityErrors.EmailAlreadyExists(email);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email,
            FirstName = firstName,
            LastName = lastName,
            Language = string.IsNullOrWhiteSpace(language) ? "en-US" : language,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            Status = true,
            PasswordState = false,
            MustChangePassword = false
        };

        var create = await userManager.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            var details = string.Join("; ", create.Errors.Select(e => e.Description));
            throw IdentityErrors.UserCreationFailed(details);
        }

        return user.Id;
    }

    public async Task<string> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw IdentityErrors.UserNotFound(userId.ToString());

        return await userManager.GenerateEmailConfirmationTokenAsync(user);
    }

    /// <summary>
    /// Case-insensitive email lookup using normalized email.
    /// Returns null if not found.
    /// </summary>
    public async Task<Guid?> FindUserIdByEmailAsync(string email, CancellationToken ct)
    {
        var normalized = userManager.NormalizeEmail(email);
        var id = await userManager.Users
            .AsNoTracking()
            .Where(u => u.NormalizedEmail == normalized)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(ct);

        return id;
    }

    // <summary>
    /// Marks EmailConfirmed=true for the given user. Returns true if updated or already confirmed.
    /// Uses direct state update (token-less) for the OTP flow.
    /// </summary>
    public async Task<bool> MarkEmailConfirmedAsync(Guid userId, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return false;

        if (user.EmailConfirmed) return true;

        user.EmailConfirmed = true;

        // Use UserManager to persist changes to keep Identity stamps consistent.
        var updated = await userManager.UpdateAsync(user);
        return updated.Succeeded;
    }
}
