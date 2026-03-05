using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Message in a choice (GigaChat chat completion response).
/// </summary>
internal sealed class GigaChatChoiceMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("function_call")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatFunctionCall? FunctionCall { get; set; }

    [JsonPropertyName("functions_state_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FunctionsStateId { get; set; }
}
