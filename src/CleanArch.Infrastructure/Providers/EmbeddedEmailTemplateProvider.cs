using Microsoft.Extensions.FileProviders;

namespace CleanArch.Infrastructure.Providers;

public sealed class EmbeddedEmailTemplateProvider : IEmailTemplateProvider
{
    private readonly ManifestEmbeddedFileProvider _files;

    public EmbeddedEmailTemplateProvider()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "EmailTemplate");
        // Root path inside the assembly where templates live
        _files = new ManifestEmbeddedFileProvider(
            typeof(EmbeddedEmailTemplateProvider).Assembly,
            "Email/Templates");
    }

    public string Read(string templateKey, string language)
    {
        var lang = string.IsNullOrWhiteSpace(language) ? "en" : language[..2].ToLowerInvariant();

        // Expected filenames: e.g. identity-confirm-email.it.html
        var candidates = new[]
        {
            $"{templateKey}.{lang}.html",
            $"{templateKey}.en.html"
        };

        foreach (var file in candidates)
        {
            var info = _files.GetFileInfo(file);
            if (info.Exists)
            {
                using var stream = info.CreateReadStream();
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                return reader.ReadToEnd();
            }
        }

        throw new FileNotFoundException($"Email template not found for key '{templateKey}' and lang '{lang}'.");
    }
}