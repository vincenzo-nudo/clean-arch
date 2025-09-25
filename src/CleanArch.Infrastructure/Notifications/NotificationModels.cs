namespace CleanArch.Infrastructure.Notifications;


public class EmailParameters
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Language { get; set; } = default!;
    public string Token { get; set; } = default!;
}
public class EmailVerificationCodeParameters : EmailParameters
{
    public required string VerificationCode { get; set; }
}
