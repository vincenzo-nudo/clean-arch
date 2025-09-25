namespace CleanArch.Infrastructure.Notifications;

public interface IEmailService
{
    Task<bool> SendRegisterConfirmationAsync(EmailParameters data, CancellationToken cancel = default);
    Task<bool> SendEmailVerificationCodeAsync(EmailVerificationCodeParameters data, CancellationToken cancel = default);
}