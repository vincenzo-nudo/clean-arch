using System.ComponentModel.DataAnnotations;

namespace CleanArch.Contracts.Commons;

public enum SignupVerificationMode
{
    EmailLink,
    EmailOtp,
    Both
}

public enum MfaProvider
{
    None = 0,
    Email = 1,
}
