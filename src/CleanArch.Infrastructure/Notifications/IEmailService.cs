namespace CleanArch.Infrastructure.Notifications;

public interface IEmailService
{
    Task<bool> SendRegisterConfirmationAsync(EmailParameters data, CancellationToken cancel = default);
}