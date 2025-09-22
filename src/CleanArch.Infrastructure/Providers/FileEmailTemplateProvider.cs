using Microsoft.Extensions.FileProviders;

namespace CleanArch.Infrastructure.Providers;
public sealed class FileEmailTemplateProvider : IEmailTemplateProvider
{
    private readonly IFileProvider _physical;    
    private readonly ILogger<FileEmailTemplateProvider> _log;

    public FileEmailTemplateProvider(
        IWebHostEnvironment env,
        IConfiguration cfg,        
        ILogger<FileEmailTemplateProvider> log)
    {
        _log = log;

        // Resolve path from config (Email:TemplatesPath).
        // Default to API wwwroot/email-templates.
        var configuredPath = cfg["EmailOptions:TemplatesPath"];
        var basePath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(env.WebRootPath ?? env.ContentRootPath, "email-templates")
            : Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(env.ContentRootPath, configuredPath);

        _physical = Directory.Exists(basePath)
            ? new PhysicalFileProvider(basePath)
            : new NullFileProvider();

        if (_physical is NullFileProvider)
            _log.LogWarning("Templates path '{BasePath}' not found. Using embedded fallbacks.", basePath);
    }

    public string Read(string templateKey, string language)
    {
        var lang = string.IsNullOrWhiteSpace(language) ? "en" : language[..2].ToLowerInvariant();

        // Try disk first
        foreach (var name in new[] { $"{templateKey}.{lang}.html", $"{templateKey}.en.html" })
        {
            var fi = _physical.GetFileInfo(name);
            if (fi.Exists)
            {
                using var s = fi.CreateReadStream();
                using var r = new StreamReader(s, Encoding.UTF8, true);
                return r.ReadToEnd();
            }
        }

        throw new FileNotFoundException($"Email template not found for key '{templateKey}' and lang '{lang}'.");
    }
}
