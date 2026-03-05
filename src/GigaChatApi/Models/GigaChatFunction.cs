using System.Text.Json.Serialization;

namespace GigaChatSharp.Models;

/// <summary>
/// Function description for GigaChat API (custom function or built-in name).
/// See: https://developers.sber.ru/docs/ru/gigachat/guides/functions/describing-custom-function
/// </summary>
public sealed class GigaChatFunction
{
    /// <summary>Function name (Latin letters, must not start with a digit).</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of what the function does (used by the model to decide when to call).</summary>
    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }

    /// <summary>JSON Schema for the function arguments (required for custom functions).</summary>
    [JsonPropertyName("parameters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatFunctionParameters? Parameters { get; set; }

    /// <summary>Optional few-shot examples (request + params) to improve argument generation.</summary>
    [JsonPropertyName("few_shot_examples")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IList<GigaChatFewShotExample>? FewShotExamples { get; set; }

    /// <summary>Optional schema of the function return value (helps the model use results).</summary>
    [JsonPropertyName("return_parameters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GigaChatFunctionParameters? ReturnParameters { get; set; }
}
