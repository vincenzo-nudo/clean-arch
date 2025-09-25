using System.Diagnostics.Metrics;

namespace CleanArch.Application;

public sealed class IdentityMetrics
{
    private readonly Counter<long> _signupAttempts;
    private readonly Histogram<double> _signupDurationMs;

    public IdentityMetrics(Meter meter)
    {
        _signupAttempts = meter.CreateCounter<long>("identity_signup_attempts");
        _signupDurationMs = meter.CreateHistogram<double>("identity_signup_duration_ms");
    }

    public void AddSignupAttempt(string result, string flow)
        => _signupAttempts.Add(1,
            new KeyValuePair<string, object?>("result", result),
            new KeyValuePair<string, object?>("flow", flow));

    public void ObserveSignupDuration(double milliseconds, string flow)
        => _signupDurationMs.Record(milliseconds,
            new KeyValuePair<string, object?>("flow", flow));
}