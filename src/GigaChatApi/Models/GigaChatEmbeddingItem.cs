using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Single embedding item in embeddings response.
/// </summary>
internal sealed class GigaChatEmbeddingItem
{
    [JsonPropertyName("object")]
    public string? Object { get; set; }

    [JsonPropertyName("embedding")]
    public float[]? Embedding { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("usage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatEmbeddingUsage? Usage { get; set; }
}

internal sealed class GigaChatEmbeddingUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }
}
