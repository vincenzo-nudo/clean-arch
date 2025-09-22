namespace CleanArch.Infrastructure.Options;

public class EmailOptions
{
    public string EmailSender { get; set; } = default!;
    public string EmailSenderName { get; set; } = default!;
    public string EmailUsername { get; set; } = default!;
    public string EmailPassword { get; set; } = default!;
    public string EmailServer { get; set; } = default!;
    public int EmailPort { get; set; }
}
