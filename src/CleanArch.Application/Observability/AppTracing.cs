namespace CleanArch.Application;

public static class AppTracing
{
    public const string SourceName = "CleanArch.Application";
    public static readonly ActivitySource Source = new(SourceName);

    public static Activity? Start(string name, ActivityKind kind = ActivityKind.Internal)
        => Source.StartActivity(name, kind);
}
