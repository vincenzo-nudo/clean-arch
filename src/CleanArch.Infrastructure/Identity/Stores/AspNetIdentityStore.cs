using CleanArch.Infrastructure.Identity.Persistence;

namespace CleanArch.Infrastructure.Identity.Stores;

// Purpose: concrete adapter over ASP.NET Identity (UserManager) that implements IIdentityStore.
// Uses GUID-based ApplicationUser.
public sealed class AspNetIdentityStore(
    UserManager<ApplicationUser> userManager,
    IdentityContext identityDb) : IIdentityStore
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
}
