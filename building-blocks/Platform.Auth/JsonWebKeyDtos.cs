using System.Text.Json.Serialization;

namespace Platform.Auth;

public sealed record JsonWebKeySetDto(
    [property: JsonPropertyName("keys")] IReadOnlyCollection<JsonWebKeyDto> Keys);

public sealed record JsonWebKeyDto(
    [property: JsonPropertyName("kty")] string KeyType,
    [property: JsonPropertyName("use")] string PublicKeyUse,
    [property: JsonPropertyName("kid")] string KeyId,
    [property: JsonPropertyName("alg")] string Algorithm,
    [property: JsonPropertyName("n")] string Modulus,
    [property: JsonPropertyName("e")] string Exponent);
