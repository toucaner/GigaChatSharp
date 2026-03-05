using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GigaChatSharp.Authentication;
using GigaChatSharp.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Embeddings;
using Microsoft.SemanticKernel.Services;

namespace GigaChatSharp.Services;

/// <summary>
/// Text embedding generation service for GigaChat API (Semantic Kernel connector).
/// </summary>
public sealed class GigaChatTextEmbeddingGenerationService : ITextEmbeddingGenerationService
{
    private const string DefaultEmbeddingsUrl = "https://gigachat.devices.sberbank.ru/api/v1/embeddings";
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly GigaChatAuthClient _authClient;
    private readonly HttpClient _httpClient;
    private readonly string _modelId;
    private readonly string _embeddingsUrl;
    private readonly ILogger? _logger;
    private readonly Dictionary<string, object?> _attributes = new();

    /// <summary>
    /// Creates a new GigaChat text embedding generation service.
    /// </summary>
    /// <param name="modelId">Model name (e.g. Embeddings, Embeddings-2, EmbeddingsGigaR).</param>
    /// <param name="authClient">Auth client that provides access tokens.</param>
    /// <param name="httpClient">Optional HTTP client.</param>
    /// <param name="embeddingsUrl">Optional embeddings endpoint URL.</param>
    /// <param name="loggerFactory">Optional logger factory.</param>
    public GigaChatTextEmbeddingGenerationService(
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? embeddingsUrl = null,
        ILoggerFactory? loggerFactory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        _modelId = modelId;
        _authClient = authClient;
        _httpClient = httpClient ?? new HttpClient();
        _embeddingsUrl = embeddingsUrl ?? DefaultEmbeddingsUrl;
        _logger = loggerFactory?.CreateLogger(typeof(GigaChatTextEmbeddingGenerationService));

        _attributes[AIServiceExtensions.ModelIdKey] = _modelId;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> Attributes => _attributes;

    /// <inheritdoc />
    public async Task<IList<ReadOnlyMemory<float>>> GenerateEmbeddingsAsync(
        IList<string> data,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Count == 0)
            return new List<ReadOnlyMemory<float>>();

        object input = data.Count == 1 ? data[0] : data;
        var request = new GigaChatEmbeddingsRequest { Model = _modelId, Input = input };
        var token = await _authClient.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _embeddingsUrl);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        httpRequest.Content = new StringContent(
            JsonSerializer.Serialize(request, JsonOptions),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessOrThrowAsync(response, cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var embeddingResponse = JsonSerializer.Deserialize<GigaChatEmbeddingsResponse>(json, JsonOptions);
        if (embeddingResponse?.Data is null || embeddingResponse.Data.Count == 0)
            return new List<ReadOnlyMemory<float>>();

        // Preserve order by index (API returns items with index matching input order)
        var result = new List<ReadOnlyMemory<float>>(embeddingResponse.Data.Count);
        var sorted = new List<(int Index, float[]? Embedding)>(embeddingResponse.Data.Count);
        foreach (var item in embeddingResponse.Data)
            sorted.Add((item.Index, item.Embedding));
        sorted.Sort((a, b) => a.Index.CompareTo(b.Index));

        foreach (var (_, embedding) in sorted)
        {
            if (embedding is null || embedding.Length == 0)
                result.Add(ReadOnlyMemory<float>.Empty);
            else
                result.Add(new ReadOnlyMemory<float>(embedding));
        }

        return result;
    }

    private async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) 
            return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        
        _logger?.LogError("GigaChat embeddings API error {StatusCode}: {Body}", response.StatusCode, body);
        
        throw new HttpRequestException($"GigaChat embeddings API request failed: {response.StatusCode}. {body}");
    }
}
