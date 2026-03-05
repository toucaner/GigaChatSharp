using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Single message in a chat request (GigaChat API format).
/// </summary>
internal sealed class GigaChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("attachments")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IList<string>? Attachments { get; set; }

    [JsonPropertyName("functions_state_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FunctionsStateId { get; set; }

    /// <summary>Function call (assistant message): name and arguments.</summary>
    [JsonPropertyName("function_call")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatFunctionCall? FunctionCall { get; set; }

    /// <summary>For role "function": name of the function that returned this result.</summary>
    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }
}
