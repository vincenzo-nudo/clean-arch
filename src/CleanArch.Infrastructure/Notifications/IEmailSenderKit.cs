namespace CleanArch.Infrastructure.Notifications;

public interface IEmailSenderKit
{
    Task<bool> SendEmailAsync(EmailOptions options, List<string> recipients, string subject, string body, List<Attachment>? attachments,
                        bool sendToAll = true, bool sendInBcc = false,int timeout = 10000, CancellationToken cancel = default);
}
