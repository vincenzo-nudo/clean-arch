using CleanArch.Infrastructure.Notifications;
using System.Net.Mime;

namespace CleanArch.Infrastructure.Email;

public sealed class EmailSenderKit : IEmailSenderKit
{
    public async Task<bool> SendEmailAsync(
        EmailOptions options,
        List<string> recipients,
        string subject,
        string body,
        List<Attachment>? attachments,
        bool sendToAll = true,
        bool sendInBcc = false,
        int timeout = 10000,
        CancellationToken cancel = default)
    {
        if (recipients?.Count == 0)
            throw new ArgumentNullException("Empty recipients address");

        cancel.ThrowIfCancellationRequested();

        var cancelRegistration = default(CancellationTokenRegistration);
        var toAddresses = recipients.FirstOrDefault() ?? string.Empty;
        var ccAddresses = string.Empty;
        var bccAddresses = string.Empty;

        if (sendToAll && recipients.Count > 1)
        {
            toAddresses = string.Join(",", recipients);
        }
        else if (!sendToAll && recipients.Count > 1)
        {
            if (sendInBcc)
                bccAddresses = string.Join(",", recipients.Skip(1));
            else
                ccAddresses = string.Join(",", recipients.Skip(1));
        }

        try
        {
            using (var smtpClient = new SmtpClient())
            {
                smtpClient.UseDefaultCredentials = false;
                smtpClient.Credentials = new System.Net.NetworkCredential(options.EmailUsername, options.EmailPassword);
                smtpClient.Host = options.EmailServer;
                smtpClient.Port = options.EmailPort;
                smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                smtpClient.EnableSsl = true;
                smtpClient.Timeout = timeout;

                using (var mailMessage = new MailMessage())
                {
                    mailMessage.From = new MailAddress(options.EmailSender, options.EmailSenderName);
                    mailMessage.To.Add(toAddresses);

                    if (!string.IsNullOrEmpty(ccAddresses))
                        mailMessage.CC.Add(ccAddresses);

                    if (!string.IsNullOrEmpty(bccAddresses))
                        mailMessage.Bcc.Add(bccAddresses);

                    if (attachments?.Count > 0)
                    {
                        foreach (var attachment in attachments)
                            mailMessage.Attachments.Add(attachment);
                    }

                    mailMessage.Subject = subject;
                    mailMessage.Body = body;
                    mailMessage.IsBodyHtml = true;
                    mailMessage.BodyEncoding = Encoding.UTF8;
                    mailMessage.SubjectEncoding = Encoding.UTF8;
                    mailMessage.HeadersEncoding = Encoding.UTF8;
                    mailMessage.DeliveryNotificationOptions = DeliveryNotificationOptions.OnFailure;

                    var htmlView = AlternateView.CreateAlternateViewFromString(body, Encoding.UTF8, MediaTypeNames.Text.Html);
                    htmlView.TransferEncoding = TransferEncoding.QuotedPrintable;
                    mailMessage.AlternateViews.Add(htmlView);

                    var tcs = new TaskCompletionSource<bool>();
                    object userToken = Guid.NewGuid();

                    smtpClient.SendCompleted += (sx, ex) =>
                    {
                        if (ex.UserState == userToken)
                        {
                            if (ex.Cancelled)
                                tcs.TrySetResult(false);
                            else if (ex.Error != null)
                                tcs.TrySetResult(false);
                            else
                            {
                                Log.Information($"email sent to: {string.Join(",", recipients)}, subject: {subject}");
                                tcs.TrySetResult(true);
                            }
                        }
                    };

                    smtpClient.SendAsync(mailMessage, userToken);
                    cancelRegistration = cancel.Register(() => smtpClient.SendAsyncCancel());

                    return await tcs.Task;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, $"Unable to send email: {string.Join(",", recipients)}, subject: {subject}");
            return false;
        }
        finally
        {
            cancelRegistration.Dispose();
        }
    }
}