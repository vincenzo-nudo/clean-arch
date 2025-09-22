namespace CleanArch.Infrastructure.Identity;
public enum DatabaseType
{
    Unknown = 0,
    PostgreSql = 1,
    MySql = 2,
    SqlServer = 3,
    Oracle = 4
}
public enum OtpPurpose
{
    Signup = 0,
    PasswordReset = 1,
    Invite = 2
}

public enum MfaProvider
{
    None = 0,
    Email = 1,
}

// Outbox status for infra/identity outbox messages.
public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3
}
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