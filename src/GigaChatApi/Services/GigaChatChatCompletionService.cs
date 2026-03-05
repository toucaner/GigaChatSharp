using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GigaChatSharp.Authentication;
using GigaChatSharp.Models;
using GigaChatSharp.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Services;
using FunctionCallContent = Microsoft.SemanticKernel.FunctionCallContent;
using FunctionResultContent = Microsoft.SemanticKernel.FunctionResultContent;

namespace GigaChatSharp.Services;

/// <summary>
/// Chat completion service for GigaChat API (Semantic Kernel connector).
/// </summary>
public sealed class GigaChatChatCompletionService : IChatCompletionService
{
    private const string DefaultChatUrl = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";
    private const int MaxAutoInvokeIterations = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly GigaChatAuthClient _authClient;
    private readonly HttpClient _httpClient;
    private readonly string _modelId;
    private readonly string _chatUrl;
    private readonly ILogger? _logger;
    private readonly IServiceProvider? _serviceProvider;
    private readonly Dictionary<string, object?> _attributes = new();

    /// <summary>
    /// Creates a new GigaChat chat completion service.
    /// </summary>
    /// <param name="modelId">Model name (e.g. GigaChat, GigaChat-2-Pro).</param>
    /// <param name="authClient">Auth client that provides access tokens.</param>
    /// <param name="httpClient">Optional HTTP client.</param>
    /// <param name="chatUrl">Optional chat completions endpoint URL.</param>
    /// <param name="loggerFactory">Optional logger factory.</param>
    /// <param name="serviceProvider">Optional service provider to resolve Kernel when not passed by caller (e.g. by agents).</param>
    public GigaChatChatCompletionService(
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? chatUrl = null,
        ILoggerFactory? loggerFactory = null,
        IServiceProvider? serviceProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        _modelId = modelId;
        _authClient = authClient;
        _httpClient = httpClient ?? new HttpClient();
        _chatUrl = chatUrl ?? DefaultChatUrl;
        _logger = loggerFactory?.CreateLogger(typeof(GigaChatChatCompletionService));
        _serviceProvider = serviceProvider;

        _attributes[AIServiceExtensions.ModelIdKey] = _modelId;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> Attributes => _attributes;

    /// <inheritdoc />
    public async Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chatHistory);

        kernel ??= TryGetKernelFromSettings(executionSettings);
        kernel ??= _serviceProvider?.GetService<Kernel>();

        var iteration = 0;
        while (true)
        {
            var list = await SendChatRequestAsync(chatHistory, executionSettings, kernel, cancellationToken)
                .ConfigureAwait(false);
            if (list.Count == 0)
                return list;

            var chatMsg = list[0];
            var functionCalls = GetFunctionCalls(chatMsg);
            var shouldInvoke = kernel != null
                               && functionCalls.Count > 0
                               && ShouldAutoInvokeFunctions(executionSettings)
                               && iteration < MaxAutoInvokeIterations;

            if (!shouldInvoke)
                return list;

            chatHistory.Add(chatMsg);
            foreach (var fc in functionCalls)
            {
                try
                {
                    var result = await fc.InvokeAsync(kernel!, cancellationToken).ConfigureAwait(false);
                    chatHistory.Add(result.ToChatMessage());
                }
                catch (Exception ex)
                {
                    chatHistory.Add(new FunctionResultContent(fc, ex).ToChatMessage());
                }
            }

            iteration++;
        }
    }

    private static bool ShouldAutoInvokeFunctions(PromptExecutionSettings? executionSettings)
    {
        var behavior = executionSettings?.FunctionChoiceBehavior;
        if (behavior is null) return true;
        return behavior is AutoFunctionChoiceBehavior;
    }

    private static IReadOnlyList<FunctionCallContent> GetFunctionCalls(ChatMessageContent message)
    {
        var list = new List<FunctionCallContent>();
        foreach (var item in message.Items)
        {
            if (item is FunctionCallContent fc)
                list.Add(fc);
        }

        return list;
    }

    private static Kernel? TryGetKernelFromSettings(PromptExecutionSettings? executionSettings)
    {
        if (executionSettings?.ExtensionData is null) return null;
        if (executionSettings.ExtensionData.TryGetValue("kernel", out var k) && k is Kernel kernel)
            return kernel;

        return null;
    }

    private async Task<IReadOnlyList<ChatMessageContent>> SendChatRequestAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings,
        Kernel? kernel,
        CancellationToken cancellationToken)
    {
        var (request, _) = BuildRequest(chatHistory, executionSettings, kernel, stream: false);
        var token = await _authClient.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _chatUrl);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        httpRequest.Content = new StringContent(
            JsonSerializer.Serialize(request, JsonOptions),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessOrThrowAsync(response, cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var completion = JsonSerializer.Deserialize<GigaChatChatResponse>(json, JsonOptions);
        if (completion?.Choices is null || completion.Choices.Count == 0)
            return Array.Empty<ChatMessageContent>();

        var list = new List<ChatMessageContent>(completion.Choices.Count);
        foreach (var choice in completion.Choices)
        {
            var msg = choice.Message ?? choice.Delta;
            if (msg is null) continue;

            var role = ParseRole(msg.Role);
            var content = msg.Content ?? string.Empty;
            var chatMsg = new ChatMessageContent(role, content);

            if (msg.FunctionCall is { } fc && !string.IsNullOrEmpty(fc.Name))
            {
                var (pluginName, functionName) = ResolveResponseFunctionName(fc.Name);
                var args = ObjectToKernelArguments(fc.Arguments);
                var functionCallContent =
                    new FunctionCallContent(functionName, pluginName, Guid.NewGuid().ToString("N"), args);

                chatMsg.Items.Add(functionCallContent);
            }

            list.Add(chatMsg);
        }

        return list;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
        ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings = null,
        Kernel? kernel = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chatHistory);

        var (request, _) = BuildRequest(chatHistory, executionSettings, kernel, stream: true);
        var token = await _authClient.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _chatUrl);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        httpRequest.Content = new StringContent(
            JsonSerializer.Serialize(request, JsonOptions),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient
            .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessOrThrowAsync(response, cancellationToken).ConfigureAwait(false);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null) break;
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;

            var data = line.Length > 5 ? line.AsSpan(5).Trim().ToString() : string.Empty;
            if (data is "[DONE]" or "") break;

            GigaChatChatResponse? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<GigaChatChatResponse>(data, JsonOptions);
            }
            catch
            {
                continue;
            }

            if (chunk?.Choices is null) continue;
            foreach (var choice in chunk.Choices)
            {
                var delta = choice.Delta ?? choice.Message;
                if (delta is null) continue;

                var role = ParseRole(delta.Role);
                var content = delta.Content ?? string.Empty;
                if (content.Length == 0 && role == AuthorRole.Assistant && string.IsNullOrEmpty(delta.Role))
                    continue; // skip empty role placeholder

                yield return new StreamingChatMessageContent(role, content, innerContent: null,
                    choiceIndex: choice.Index);
            }
        }
    }

    private (GigaChatChatRequest Request, HashSet<string>? FunctionNamesSet) BuildRequest(ChatHistory chatHistory,
        PromptExecutionSettings? executionSettings, Kernel? kernel, bool stream)
    {
        var functions = GetFunctions(executionSettings, kernel);
        var functionNamesSet = functions.Count > 0 ? GetFunctionNamesSet(functions) : null;

        var messages = new List<GigaChatMessage>(chatHistory.Count);
        var historyList = chatHistory.ToList();
        for (var i = 0; i < historyList.Count; i++)
        {
            var msg = historyList[i];
            var role = ToGigaChatRole(msg.Role);
            var content = msg.Content ?? string.Empty;
            var gigaMsg = new GigaChatMessage { Role = role, Content = content };

            // Assistant message with function call (name in our format PluginName-functionName)
            var functionCall = GetFunctionCallFromMessage(msg, functionNamesSet);
            if (functionCall != null)
            {
                gigaMsg.FunctionCall = functionCall;
                gigaMsg.Content = string.Empty;
            }

            // Function result message: set name and ensure content is valid JSON (GigaChat requires non-empty JSON string)
            if (role == "function")
            {
                var name = GetFunctionNameFromMessage(msg)
                           ?? (i > 0 ? GetFunctionCallFromMessage(historyList[i - 1], functionNamesSet)?.Name : null);
                if (!string.IsNullOrEmpty(name))
                    gigaMsg.Name = name;
                gigaMsg.Content = NormalizeFunctionResultContent(content);
            }

            messages.Add(gigaMsg);
        }

        // GigaChat requires: every assistant function_call must be followed by a function result message.
        // If not (e.g. user sent history before adding the result), clear the trailing function_call to avoid 422.
        EnsureFunctionCallsHaveResults(messages);

        var request = new GigaChatChatRequest
        {
            Model = _modelId,
            Messages = messages,
            Stream = stream
        };

        if (functions.Count > 0)
        {
            request.Functions = functions;
            request.FunctionCall = GetFunctionCallMode(executionSettings, functions.Count);
        }

        if (executionSettings is GigaChatPromptExecutionSettings gigaSettings)
        {
            if (gigaSettings.Temperature.HasValue)
                request.Temperature = (float)gigaSettings.Temperature.Value;
            if (gigaSettings.MaxTokens.HasValue)
                request.MaxTokens = gigaSettings.MaxTokens.Value;
            if (gigaSettings.TopP.HasValue) request.TopP = gigaSettings.TopP.Value;
            if (gigaSettings.RepetitionPenalty.HasValue)
                request.RepetitionPenalty = gigaSettings.RepetitionPenalty.Value;
            if (gigaSettings.UpdateInterval.HasValue) request.UpdateInterval = gigaSettings.UpdateInterval.Value;
        }
        else if (executionSettings is not null && executionSettings.ExtensionData is not null)
        {
            if (executionSettings.ExtensionData.TryGetValue("temperature", out var temp) && temp is double t)
                request.Temperature = (float)t;
            if (executionSettings.ExtensionData.TryGetValue("max_tokens", out var max) && max is int m)
                request.MaxTokens = m;
        }

        return (request, functionNamesSet);
    }

    private static IList<object> GetFunctions(PromptExecutionSettings? executionSettings, Kernel? kernel)
    {
        if (executionSettings is GigaChatPromptExecutionSettings gigaSettings &&
            gigaSettings.Functions is { Count: > 0 } explicitList)
            return explicitList.Cast<object>().ToList();

        if (kernel != null)
        {
            var fromKernel = GigaChatFunctionConverter.FromKernel(kernel);
            if (fromKernel.Count > 0)
                return fromKernel.Cast<object>().ToList();
        }

        return new List<object>();
    }

    private static object? GetFunctionCallMode(PromptExecutionSettings? executionSettings, int functionCount)
    {
        if (executionSettings is GigaChatPromptExecutionSettings { FunctionCall: not null } gigaSettings)
            return gigaSettings.FunctionCall;

        // Default: "auto" when functions are present
        return functionCount > 0 ? "auto" : null;
    }

    private static HashSet<string> GetFunctionNamesSet(IEnumerable<object> functions)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in functions)
        {
            if (f is GigaChatFunction gf && !string.IsNullOrEmpty(gf.Name))
                set.Add(gf.Name);
        }

        return set;
    }

    /// <summary>
    /// Resolves function call name. Some connectors put PluginName/FunctionName in reverse order
    /// </summary>
    private static GigaChatFunctionCall? GetFunctionCallFromMessage(ChatMessageContent msg,
        HashSet<string>? functionNamesSet = null)
    {
        foreach (var item in msg.Items)
        {
            if (item is FunctionCallContent fc)
            {
                var name = ResolveFunctionCallName(fc.PluginName, fc.FunctionName, functionNamesSet);
                if (string.IsNullOrEmpty(name)) continue;
                var arguments = fc.Arguments is null ? null : ArgumentsToObject(fc.Arguments);
                return new GigaChatFunctionCall { Name = name, Arguments = arguments };
            }
        }

        return null;
    }

    private static string? ResolveFunctionCallName(string? pluginName, string? functionName,
        HashSet<string>? allowedNames)
    {
        var a = pluginName ?? string.Empty;
        var b = functionName ?? string.Empty;
        if (string.IsNullOrEmpty(a)) return string.IsNullOrEmpty(b) ? null : b;
        if (string.IsNullOrEmpty(b)) return a;

        var sep = GigaChatFunctionConverter.PluginFunctionSeparator;
        var namePluginFirst = $"{a}{sep}{b}";
        var nameFunctionFirst = $"{b}{sep}{a}";

        if (allowedNames is { Count: > 0 })
        {
            if (allowedNames.Contains(namePluginFirst)) return namePluginFirst;
            if (allowedNames.Contains(nameFunctionFirst)) return nameFunctionFirst;
        }

        return namePluginFirst;
    }

    private static object? ArgumentsToObject(KernelArguments arguments)
    {
        try
        {
            var dict = new Dictionary<string, object?>();
            foreach (var key in arguments.Names)
                dict[key] = arguments[key];
            return dict;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetFunctionNameFromMessage(ChatMessageContent msg)
    {
        if (msg.Metadata is { } meta && meta.TryGetValue("Name", out var nameObj))
            return nameObj?.ToString();

        foreach (var item in msg.Items)
        {
            if (item is FunctionResultContent frc)
            {
                var fn = frc.FunctionName ?? frc.PluginName;
                if (!string.IsNullOrEmpty(fn)) return fn;
                // Full name: PluginName-function_name (see GigaChatFunctionConverter.PluginFunctionSeparator)
                var pn = frc.PluginName ?? "";
                var fName = frc.FunctionName ?? "";
                if (string.IsNullOrEmpty(pn)) return fName;
                if (string.IsNullOrEmpty(fName)) return pn;
                return $"{pn}_{fName}";
            }
        }

        return null;
    }

    /// <summary>
    /// GigaChat requires function result message content to be a non-empty valid JSON string.
    /// - Empty content → "{}".
    /// - Valid JSON (object or array) → returned as-is.
    /// - Plain text or invalid JSON → wrapped as {"result": "..."} so the API receives valid JSON.
    /// </summary>
    private static string NormalizeFunctionResultContent(string content)
    {
        var s = content.Trim() ?? "";
        if (s.Length == 0) return "{}";

        var wrapped = JsonSerializer.Serialize(new Dictionary<string, string> { ["result"] = s });

        if ((s.StartsWith('{') && s.EndsWith('}')) || (s.StartsWith('[') && s.EndsWith(']')))
        {
            try
            {
                using var _ = JsonDocument.Parse(s);
                return s;
            }
            catch (JsonException)
            {
                return wrapped;
            }
        }

        return wrapped;
    }

    /// <summary>
    /// Removes function_call from any assistant message that is not followed by a valid function result,
    /// so GigaChat API does not return 422 "every assistant function call must have a result in history".
    /// </summary>
    private static void EnsureFunctionCallsHaveResults(IReadOnlyList<GigaChatMessage> messages)
    {
        for (var i = 0; i < messages.Count; i++)
        {
            var curr = messages[i];
            if (curr.Role != "assistant" || curr.FunctionCall is null) continue;

            var nextIdx = i + 1;
            var hasResult = nextIdx < messages.Count
                            && messages[nextIdx].Role == "function"
                            && !string.IsNullOrEmpty(messages[nextIdx].Name);

            if (!hasResult)
                curr.FunctionCall = null;
        }
    }

    /// <summary>
    /// Разбирает имя функции из ответа API в (pluginName, functionName). GigaChat всегда возвращает тот же формат,
    /// что мы отправляем: "PluginName-function_name" (разделитель '-'). Разбиваем по первому '-' и получаем правильный порядок.
    /// </summary>
    private static (string PluginName, string FunctionName) ResolveResponseFunctionName(string fullName)
    {
        var (first, second) = SplitByFirst(fullName, GigaChatFunctionConverter.PluginFunctionSeparator);
        if (string.IsNullOrEmpty(second))
            (first, second) = SplitByFirst(fullName, '_');
        return (first, second);
    }

    private static (string First, string Second) SplitByFirst(string fullName, char separator)
    {
        if (string.IsNullOrEmpty(fullName)) return ("", "");
        var i = fullName.IndexOf(separator);
        if (i <= 0) return ("", fullName);
        return (fullName[..i], fullName[(i + 1)..]);
    }

    private static string GetKernelPluginList(Kernel? kernel)
    {
        if (kernel is null) return "(kernel is null)";
        try
        {
            var parts = new List<string>();
            foreach (var plugin in kernel.Plugins)
            {
                var funcNames = plugin.GetFunctionsMetadata().Select(m => m.Name).ToList();
                parts.Add($"{plugin.Name}: [{string.Join(", ", funcNames)}]");
            }

            return parts.Count == 0 ? "(no plugins)" : string.Join("; ", parts);
        }
        catch (Exception ex)
        {
            return $"(error: {ex.Message})";
        }
    }

    private static KernelArguments ObjectToKernelArguments(object? arguments)
    {
        var ka = new KernelArguments();
        if (arguments is null) return ka;
        if (arguments is JsonElement je && je.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in je.EnumerateObject())
                ka[prop.Name] = prop.Value.ValueKind switch
                {
                    JsonValueKind.String => prop.Value.GetString(),
                    JsonValueKind.Number => prop.Value.TryGetInt64(out var l) ? l : prop.Value.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => prop.Value.ToString()
                };
            return ka;
        }

        if (arguments is IReadOnlyDictionary<string, object?> dict)
        {
            foreach (var kv in dict)
                ka[kv.Key] = kv.Value;
            return ka;
        }

        return ka;
    }

    private static string ToGigaChatRole(AuthorRole role)
    {
        var label = role.Label.Trim().ToLowerInvariant();
        switch (label)
        {
            case "system":
                return "system";
            case "user":
                return "user";
            case "assistant":
                return "assistant";
            case "function":
            case "tool":
                return "function";
            default:
                return "user";
        }
    }

    private static AuthorRole ParseRole(string? role)
    {
        if (string.IsNullOrEmpty(role))
            return AuthorRole.Assistant;

        return role.Trim().ToLowerInvariant() switch
        {
            "system" => AuthorRole.System,
            "user" => AuthorRole.User,
            "assistant" => AuthorRole.Assistant,
            _ => AuthorRole.Assistant
        };
    }

    private async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        _logger?.LogError("GigaChat API error {StatusCode}: {Body}", response.StatusCode, body);

        throw new HttpRequestException($"GigaChat API request failed: {response.StatusCode}. {body}");
    }
}
