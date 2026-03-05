using System.Text.Json.Serialization;

namespace GigaChatSharp.Authentication;

/// <summary>
/// Response from GigaChat OAuth token endpoint.
/// </summary>
internal sealed class GigaChatTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("expires_at")]
    public long ExpiresAt { get; set; }
}
