namespace CleanArch.Infrastructure.Email;

public class EmailTemplateTextsSet
{
    public string Subject { get; set; } = default!;
    public string Preheader { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string Greeting { get; set; } = default!;
    public string Body { get; set; } = default!;
    public string Button { get; set; } = default!;
    public string Support { get; set; } = default!;
    public string ThankYou { get; set; } = default!;
    public string Footer { get; set; } = default!;
}
