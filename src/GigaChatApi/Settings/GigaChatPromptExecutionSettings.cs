using System.Text.Json.Serialization;
using GigaChatSharp.Models;
using Microsoft.SemanticKernel;

namespace GigaChatSharp.Settings;

/// <summary>
/// GigaChat-specific prompt execution settings.
/// </summary>
public sealed class GigaChatPromptExecutionSettings : PromptExecutionSettings
{
    /// <summary>
    /// Temperature (0..2). Higher values increase randomness.
    /// </summary>
    [JsonPropertyName("temperature")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Temperature { get; set; }

    /// <summary>
    /// Maximum number of tokens to generate.
    /// </summary>
    [JsonPropertyName("max_tokens")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxTokens { get; set; }

    /// <summary>
    /// Top-p (nucleus) sampling. 0..1.
    /// </summary>
    [JsonPropertyName("top_p")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? TopP { get; set; }

    /// <summary>
    /// Repetition penalty. Values &gt; 1 reduce repetition.
    /// </summary>
    [JsonPropertyName("repetition_penalty")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? RepetitionPenalty { get; set; }

    /// <summary>
    /// In streaming mode: minimum interval in seconds between token chunks.
    /// </summary>
    [JsonPropertyName("update_interval")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? UpdateInterval { get; set; }

    /// <summary>
    /// Optional explicit list of GigaChat functions. If not set, functions are taken from the kernel plugins when kernel is provided.
    /// </summary>
    [JsonPropertyName("functions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IList<GigaChatFunction>? Functions { get; set; }

    /// <summary>
    /// Function call mode: "none", "auto", or a specific function name (e.g. "weather_forecast").
    /// When using with kernel plugins, "auto" is used by default when functions are present.
    /// </summary>
    [JsonPropertyName("function_call")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? FunctionCall { get; set; }
}
