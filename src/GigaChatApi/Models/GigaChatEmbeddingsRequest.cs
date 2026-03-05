using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Request body for POST /embeddings (GigaChat API).
/// </summary>
internal sealed class GigaChatEmbeddingsRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Single string or array of strings to embed.
    /// </summary>
    [JsonPropertyName("input")]
    public object Input { get; set; } = string.Empty;
}
