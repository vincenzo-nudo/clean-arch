namespace CleanArch.Infrastructure.Email;

public static class EmailTemplateTexts
{
    public static readonly Dictionary<string, EmailTemplateTextsSet> RegisterConfirmation = new()
    {
        ["en-US"] = new EmailTemplateTextsSet
        {
            Subject = "Welcome to {0}! Please confirm your email",
            Preheader = "Thanks for trying out {0}. We’ve pulled together some information and resources to help you get started.",
            Title = "Welcome Email",
            Greeting = "Welcome, {0}!",
            Body = "Thanks for trying {0}. We’re thrilled to have you on board. To get the most out of {0}, please complete this next step:",
            Button = "Confirm Email",
            Support = "If you have any questions, feel free to <a href=\"mailto:{0}\" title=\"Contact Support\">email our customer success team</a>. We’re lightning quick at replying!",
            ThankYou = "Thank you,<br>The {0} Team",
            Footer = "&copy; {0} {1}. All rights reserved."
        },        
    };
    public static readonly Dictionary<string, EmailTemplateTextsSet> OtpRegister = new()
    {
        ["en-US"] = new EmailTemplateTextsSet
        {
            Subject = "Your {0} verification code",
            Preheader = "Use this code to confirm your email. The code expires in {1} minutes.",
            Title = "Confirm your email",
            Greeting = "Welcome, {0}!",
            Body = "Use the verification code below to confirm your email and finish setting up your {0} account.",
            Button = "",
            Support = "If you have questions, please <a href=\"mailto:{0}\" title=\"Contact Support\">email our support team</a>. We're here to help!",
            ThankYou = "Thank you,<br>The {0} Team",
            Footer = "&copy; {0} {1}. All rights reserved."
        } 
    };
}
