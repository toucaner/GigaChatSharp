using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Token usage in a completion response.
/// </summary>
internal sealed class GigaChatUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }

    [JsonPropertyName("precached_prompt_tokens")]
    public int PrecachedPromptTokens { get; set; }
}
