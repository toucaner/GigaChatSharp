using GigaChatSharp.Authentication;
using GigaChatSharp.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;

namespace GigaChatSharp.Extensions;

/// <summary>
/// Extension methods for adding GigaChat chat completion to the service collection.
/// </summary>
public static class GigaChatServiceCollectionExtensions
{
    /// <summary>
    /// Adds GigaChat chat completion service to the service collection.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="modelId">Model name.</param>
    /// <param name="apiKey">Base64-encoded authorization key (ClientId:ClientSecret).</param>
    /// <param name="scope">Scope.</param>
    /// <param name="serviceId">Optional service ID.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddGigaChatChatCompletion(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        return AddGigaChatChatCompletion(services, modelId, apiKey, httpClient: null, scope, serviceId);
    }

    /// <summary>
    /// Adds GigaChat chat completion service with custom HTTP client.
    /// </summary>
    public static IServiceCollection AddGigaChatChatCompletion(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        var authClient = new GigaChatAuthClient(apiKey, scope, httpClient);
        return services.AddGigaChatChatCompletion(modelId, authClient, httpClient, serviceId);
    }

    /// <summary>
    /// Adds GigaChat chat completion service using an existing auth client.
    /// </summary>
    public static IServiceCollection AddGigaChatChatCompletion(
        this IServiceCollection services,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        return services.AddKeyedSingleton<IChatCompletionService>(serviceId, (serviceProvider, _) =>
        {
            var loggerFactory = serviceProvider.GetService<ILoggerFactory>();
            return new GigaChatChatCompletionService(
                modelId,
                authClient,
                httpClient,
                loggerFactory: loggerFactory,
                serviceProvider: serviceProvider);
        });
    }

    #region Chat Client (IChatClient)

    /// <summary>
    /// Adds GigaChat as <see cref="IChatClient"/> (Microsoft.Extensions.AI abstraction). Use for GetResponseAsync / GetStreamingResponseAsync.
    /// </summary>
    public static IServiceCollection AddGigaChatChatClient(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        return AddGigaChatChatClient(services, modelId, apiKey, httpClient: null, scope, serviceId);
    }

    /// <summary>
    /// Adds GigaChat as IChatClient with custom HTTP client.
    /// </summary>
    public static IServiceCollection AddGigaChatChatClient(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        var authClient = new GigaChatAuthClient(apiKey, scope, httpClient);
        return services.AddGigaChatChatClient(modelId, authClient, httpClient, serviceId);
    }

    /// <summary>
    /// Adds GigaChat as IChatClient using an existing auth client.
    /// </summary>
    public static IServiceCollection AddGigaChatChatClient(
        this IServiceCollection services,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        return services.AddKeyedSingleton<IChatClient>(serviceId, (serviceProvider, _) =>
        {
            var loggerFactory = serviceProvider.GetService<ILoggerFactory>();
            var chatCompletion = new GigaChatChatCompletionService(
                modelId,
                authClient,
                httpClient,
                loggerFactory: loggerFactory);
            return chatCompletion.AsChatClient();
        });
    }

    #endregion

    #region Text Embeddings

    /// <summary>
    /// Adds GigaChat text embedding generation service to the service collection.
    /// </summary>
    public static IServiceCollection AddGigaChatTextEmbeddingGeneration(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        return AddGigaChatTextEmbeddingGeneration(services, modelId, apiKey, httpClient: null, scope, serviceId);
    }

    /// <summary>
    /// Adds GigaChat text embedding generation service with custom HTTP client.
    /// </summary>
    public static IServiceCollection AddGigaChatTextEmbeddingGeneration(
        this IServiceCollection services,
        string modelId,
        string apiKey,
        HttpClient? httpClient,
        string scope = GigaChatScope.Pers,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        var authClient = new GigaChatAuthClient(apiKey, scope, httpClient);
        return services.AddGigaChatTextEmbeddingGeneration(modelId, authClient, httpClient, serviceId);
    }

    /// <summary>
    /// Adds GigaChat text embedding generation service using an existing auth client.
    /// </summary>
    public static IServiceCollection AddGigaChatTextEmbeddingGeneration(
        this IServiceCollection services,
        string modelId,
        GigaChatAuthClient authClient,
        HttpClient? httpClient = null,
        string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelId);
        ArgumentNullException.ThrowIfNull(authClient);

        return services.AddKeyedSingleton<ITextEmbeddingGenerationService>(serviceId, (serviceProvider, _) =>
        {
            var loggerFactory = serviceProvider.GetService<ILoggerFactory>();
            return new GigaChatTextEmbeddingGenerationService(
                modelId,
                authClient,
                httpClient,
                loggerFactory: loggerFactory);
        });
    }

    #endregion
}
