namespace CleanArch.Infrastructure.Identity;


/// <summary>
/// Available roles for application users.
/// </summary>
public enum AppUserRole
{
    [Display(Name = "Administrator")]
    CompanyAdmin,

    [Display(Name = "Standard User")]
    User,

    [Display(Name = "System Administrator")]
    SystemAdmin,
}
