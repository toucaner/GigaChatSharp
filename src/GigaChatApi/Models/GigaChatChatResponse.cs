using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Non-streaming chat completion response (GigaChat API).
/// </summary>
internal sealed class GigaChatChatResponse
{
    [JsonPropertyName("choices")]
    public IList<GigaChatChoice>? Choices { get; set; }

    [JsonPropertyName("created")]
    public long Created { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("usage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatUsage? Usage { get; set; }

    [JsonPropertyName("object")]
    public string? Object { get; set; }
}
