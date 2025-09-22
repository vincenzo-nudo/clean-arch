using CleanArch.Infrastructure.Notifications;
using CleanArch.Infrastructure.Providers;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace CleanArch.Infrastructure.Email;

public class EmailService : IEmailService
{
    private readonly EmailOptions _emailOptions;
    private readonly ProductOptions _productOptions;
    private readonly IEmailTemplateProvider _templateProvider;
    private readonly IEmailSenderKit _mailKit;
    public EmailService(
        IOptions<EmailOptions> emailOptions, 
        IOptions<ProductOptions> productOptions, 
        IEmailTemplateProvider templateProvider,
        IEmailSenderKit mailKit)
    {
        _emailOptions = emailOptions.Value;
        _productOptions = productOptions.Value;
        _mailKit = mailKit;
        _templateProvider = templateProvider;
    }

    public async Task<bool> SendRegisterConfirmationAsync(EmailParameters data, CancellationToken cancel = default)
    {
        var lang = DenormalizeCulture(data.Language);
        var texts = GetTextsOrDefault(EmailTemplateTexts.RegisterConfirmation, data.Language, "en-US");

        var html = _templateProvider.Read("identity-confirm-email", lang!);

        // Common placeholders (product_name, product_web_site, support_email, name, year, header_title)
        html = ReplaceCommonPlaceholders(html, data);

        html = ReplaceTemplateTexts(html, texts, data);
        
        var subject = GetSubject(texts);
        return await _mailKit.SendEmailAsync(_emailOptions, new List<string> { data.Email }, subject, html, null, true, false, 10000, cancel);

    }

    private static EmailTemplateTextsSet GetTextsOrDefault(IReadOnlyDictionary<string, EmailTemplateTextsSet> dict, string lang, string defaultLang)
    {
        // Try exact key
        if (dict.TryGetValue(lang, out var t)) return t;

        // Try case-insensitive match
        var kv = dict.FirstOrDefault(kv => string.Equals(kv.Key, lang, StringComparison.OrdinalIgnoreCase));
        if (!kv.Equals(default(KeyValuePair<string, EmailTemplateTextsSet>))) return kv.Value;

        // Try language without region (e.g., "en" for "en-us")
        var dash = lang.IndexOf('-');
        if (dash > 0)
        {
            var neutral = lang[..dash];
            kv = dict.FirstOrDefault(k => k.Key.StartsWith(neutral, StringComparison.OrdinalIgnoreCase));
            if (!kv.Equals(default(KeyValuePair<string, EmailTemplateTextsSet>))) return kv.Value;
        }

        // Fallback
        return dict.First(k => string.Equals(k.Key, defaultLang, StringComparison.OrdinalIgnoreCase)).Value;
    }
    private string GetSubject(EmailTemplateTextsSet texts, int? minutes = null)
       => Fmt(texts.Subject, _productOptions.Name, minutes?.ToString());
    private string ReplaceCommonPlaceholders(string html, EmailParameters data)
    {
        return html
            .Replace("{{name}}", GetFullName(data))
            .Replace("{{product_name}}", _productOptions.Name)
            .Replace("{{product_web_site}}", _productOptions.WebSite)
            .Replace("{{support_email}}", _productOptions.SupportEmail)
            .Replace("{{header_title}}", _productOptions.Name)
            .Replace("{{year}}", DateTime.Now.Year.ToString());
    }
    private string GetFullName(EmailParameters data)
    {
        var fullName = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(data.FirstName)) fullName.Append(data.FirstName).Append(' ');
        if (!string.IsNullOrWhiteSpace(data.LastName)) fullName.Append(data.LastName);
        if (fullName.Length == 0) fullName.Append(data.Email);
        return fullName.ToString().Trim();
    }

    private string ReplaceTemplateTexts(
       string html,
       EmailTemplateTextsSet texts,
       EmailParameters data,       
       string? code = null,
       int? minutes = null)
    {
        var fullName = GetFullName(data);
        var minStr = minutes?.ToString();

        // Primary placeholders (new templates)
        html = html
            .Replace("{{title}}", Fmt(texts.Title, _productOptions.Name))
            .Replace("{{preheader}}", Fmt(texts.Preheader, _productOptions.Name, minStr))
            .Replace("{{greeting}}", Fmt(texts.Greeting, fullName))
            .Replace("{{body}}", Fmt(texts.Body, _productOptions.Name))
            .Replace("{{button}}", texts.Button ?? string.Empty)
            .Replace("{{support}}", Fmt(texts.Support, _productOptions.SupportEmail))
            .Replace("{{thank_you}}", Fmt(texts.ThankYou, _productOptions.Name))
            .Replace("{{footer}}", Fmt(texts.Footer, _productOptions.Name, DateTime.Now.Year.ToString()));

        if (code is not null)
            html = html.Replace("{{verification_code}}", code);

        // Back-compat placeholders (old templates that used {{body_text}} / {{button_text}})
        html = html
            .Replace("{{body_text}}", Fmt(texts.Body, _productOptions.Name))
            .Replace("{{button_text}}", texts.Button ?? string.Empty);

        return html;
    }

    /// <summary>
    /// Safe formatter: replaces {0} and {1} if present. Never throws FormatException.
    /// </summary>
    private string Fmt(string s, string? a0 = null, string? a1 = null)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        if (a0 is not null) s = s.Replace("{0}", a0);
        if (a1 is not null) s = s.Replace("{1}", a1);
        return s;
    }

    private string? DenormalizeCulture(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var s = input.Trim().Replace('_', '-');

        // Fast path if valid culture
        try
        {
            var culture = CultureInfo.GetCultureInfo(s);
            return culture.TwoLetterISOLanguageName; // e.g. "en" from "en-US"
        }
        catch
        {
            // Fallback mapping for common cases
            return s.ToLowerInvariant() switch
            {
                "it-it" => "it",
                "fr-fr" => "fr",
                "en-us" => "en",
                _ => null
            };
        }
    }

}
