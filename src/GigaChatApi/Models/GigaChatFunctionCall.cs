using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Function call in assistant message (GigaChat API).
/// </summary>
internal sealed class GigaChatFunctionCall
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("arguments")]
    public object? Arguments { get; set; }
}
