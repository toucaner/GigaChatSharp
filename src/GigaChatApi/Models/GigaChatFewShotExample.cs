using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Few-shot example for a GigaChat function (user request + expected params).
/// </summary>
public sealed class GigaChatFewShotExample
{
    [JsonPropertyName("request")]
    public string Request { get; set; } = string.Empty;

    [JsonPropertyName("params")]
    public IReadOnlyDictionary<string, object?> Params { get; set; } = new Dictionary<string, object?>();
}
