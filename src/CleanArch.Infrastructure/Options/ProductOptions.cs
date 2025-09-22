namespace CleanArch.Infrastructure.Options;

public class ProductOptions
{
    public string Name { get; set; } = default!;
    public string WebSite { get; set; } = default!;
    public string SupportEmail { get; set; } = default!;
    public string FrontendBaseUrl { get; set; } = default!;
}
