namespace CleanArch.Infrastructure.Identity.Persistence;
public static class SeedInitialData
{
    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        
        var identityContext = serviceProvider.GetRequiredService<IdentityContext>();        
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();


        // 1) ROLES
        var roles = new[]
        {
            AppUserRole.SystemAdmin.ToString(),
            AppUserRole.CompanyAdmin.ToString(),
            AppUserRole.User.ToString(),
        };

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }

        // 2) SUPER-ADMIN USER
        var superAdminEmail = "admin@clean-arch.com";
        var superAdmin = await userManager.FindByEmailAsync(superAdminEmail);
        if (superAdmin == null)
        {
            var newUser = new ApplicationUser
            {
                UserName = superAdminEmail,
                Email = superAdminEmail,
                FirstName = "Admin",
                LastName = "CleanArch",
                EmailConfirmed = true,
                Language = "en-US",
                Status = true,
                CreatedAt = DateTime.UtcNow
            };

            // WARNING: set a safe password in secrets/env in real deployments.
            var result = await userManager.CreateAsync(newUser, "??CleanArch25!!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(newUser, AppUserRole.SystemAdmin.ToString());
            }
            else
            {
                var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}:{e.Description}"));
                throw new Exception($"SuperAdmin creation failed: {errors}");
            }
        } 
    }
}
