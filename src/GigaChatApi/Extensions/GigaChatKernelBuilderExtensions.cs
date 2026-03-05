using GigaChatSharp.Authentication;
using Microsoft.SemanticKernel;

namespace GigaChatSharp.Extensions;

/// <summary>
/// Extension methods for adding GigaChat chat completion to the kernel builder.
/// </summary>
public static class GigaChatKernelBuilderExtensions
{
    /// <summary>
    /// Adds GigaChat chat completion service to the kernel builder.
    /// </summary>
    /// <param name="builder">Kernel builder.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="apiKey">Base64-encoded authorization key (ClientId:ClientSecret).</param>
    /// <param name="scope">Scope.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same builder instance.</returns>
    public static IKernelBuilder AddGigaChatChatCompletion(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatChatCompletion(modelId, apiKey, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat chat completion service to the kernel builder with custom HTTP client.
    /// </summary>
    /// <param name="builder">Kernel builder.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="apiKey">Base64-encoded authorization key.</param>
    /// <param name="httpClient">Custom HTTP client (e.g. for proxy or SSL).</param>
    /// <param name="scope">Scope.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same builder instance.</returns>
    public static IKernelBuilder AddGigaChatChatCompletion(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatChatCompletion(modelId, apiKey, httpClient, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat chat completion service using an existing auth client.
    /// </summary>
    /// <param name="builder">Kernel builder.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="authClient">GigaChat auth client.</param>
    /// <param name="httpClient">Optional HTTP client.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same builder instance.</returns>
    public static IKernelBuilder AddGigaChatChatCompletion(
        this IKernelBuilder builder,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        builder.Services.AddGigaChatChatCompletion(modelId, authClient, httpClient, serviceId);
        return builder;
    }

    #region Chat Client (IChatClient)

    /// <summary>
    /// Adds GigaChat as <see cref="Microsoft.Extensions.AI.IChatClient"/> to the kernel builder (Microsoft.Extensions.AI abstraction).
    /// </summary>
    /// <param name="builder">Kernel builder.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="apiKey">Base64-encoded authorization key.</param>
    /// <param name="scope">Scope.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same builder instance.</returns>
    public static IKernelBuilder AddGigaChatChatClient(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatChatClient(modelId, apiKey, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat as IChatClient with custom HTTP client.
    /// </summary>
    public static IKernelBuilder AddGigaChatChatClient(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatChatClient(modelId, apiKey, httpClient, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat as IChatClient using an existing auth client.
    /// </summary>
    public static IKernelBuilder AddGigaChatChatClient(
        this IKernelBuilder builder,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        builder.Services.AddGigaChatChatClient(modelId, authClient, httpClient, serviceId);
        return builder;
    }

    #endregion

    #region Text Embeddings

    /// <summary>
    /// Adds GigaChat text embedding generation service to the kernel builder.
    /// </summary>
    /// <param name="builder">Kernel builder.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="apiKey">Base64-encoded authorization key.</param>
    /// <param name="scope">Scope.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same builder instance.</returns>
    public static IKernelBuilder AddGigaChatTextEmbeddingGeneration(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatTextEmbeddingGeneration(modelId, apiKey, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat text embedding generation service with custom HTTP client.
    /// </summary>
    public static IKernelBuilder AddGigaChatTextEmbeddingGeneration(
        this IKernelBuilder builder,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        builder.Services.AddGigaChatTextEmbeddingGeneration(modelId, apiKey, httpClient, scope, serviceId);
        return builder;
    }

    /// <summary>
    /// Adds GigaChat text embedding generation service using an existing auth client.
    /// </summary>
    public static IKernelBuilder AddGigaChatTextEmbeddingGeneration(
        this IKernelBuilder builder,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        builder.Services.AddGigaChatTextEmbeddingGeneration(modelId, authClient, httpClient, serviceId);
        return builder;
    }

    #endregion
}
