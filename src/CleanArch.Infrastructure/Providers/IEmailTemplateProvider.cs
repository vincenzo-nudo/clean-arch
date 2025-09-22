namespace CleanArch.Infrastructure.Providers;

// reads embedded HTML templates from the Infrastructure assembly.
// It searches by template key + language and falls back to English.
public interface IEmailTemplateProvider
{
    string Read(string templateKey, string language);
}
