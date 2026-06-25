namespace Platform.Api.Authentication;

public sealed class DevelopmentAuthenticationOptions
{
    public const string SectionName = "Authentication:Development";

    public bool Enabled { get; set; }

    public string UserEmailHeaderName { get; set; } = "X-Dev-User-Email";
}
