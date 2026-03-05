using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Single choice in chat completion response.
/// </summary>
internal sealed class GigaChatChoice
{
    [JsonPropertyName("message")]
    public GigaChatChoiceMessage? Message { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; set; }

    [JsonPropertyName("delta")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatChoiceMessage? Delta { get; set; }
}
