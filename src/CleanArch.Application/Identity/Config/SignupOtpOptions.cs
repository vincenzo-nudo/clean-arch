namespace CleanArch.Application.Identity;

public sealed class SignupOtpOptions
{
    public int OtpCodeDigits { get; set; } = 6;
    public int OtpWindowMinutes { get; set; } = 10;
    public int OtpMaxAttempts { get; set; } = 5;
    public int OtpResendCooldownSeconds { get; set; } = 30;
    public int OtpResetSessionMinutes { get; set; } = 10;
}