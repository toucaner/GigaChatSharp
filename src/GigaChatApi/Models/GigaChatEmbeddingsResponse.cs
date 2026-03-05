using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Response from POST /embeddings (GigaChat API).
/// </summary>
internal sealed class GigaChatEmbeddingsResponse
{
    [JsonPropertyName("object")]
    public string? Object { get; set; }

    [JsonPropertyName("data")]
    public IList<GigaChatEmbeddingItem>? Data { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }
}
