namespace Platform.Auth;

public sealed class AppTokenKeyOptions
{
    public string KeyId { get; init; } = "";

    public string? PrivateKeyPem { get; init; }

    public string? PublicKeyPem { get; init; }
}
