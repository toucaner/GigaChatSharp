# GigaChatSharp

Библиотека-коннектор для подключения [GigaChat API](https://developers.sber.ru/docs/ru/gigachat/api/overview) к [Microsoft Semantic Kernel](https://learn.microsoft.com/en-us/semantic-kernel/).

- **Chat Completion** — обычные и потоковые ответы (streaming)
- **Text Embeddings** — генерация векторных представлений текста (RAG, поиск)
- **OAuth 2.0** — получение и кэширование access token по ключу авторизации (Base64)
- **Настройки** — температура, top_p, max_tokens, repetition_penalty (через `GigaChatPromptExecutionSettings`)
- **Интеграция с Kernel** — `AddGigaChatChatCompletion`, `AddGigaChatChatClient` (IChatClient), `AddGigaChatTextEmbeddingGeneration` для `IKernelBuilder` и `IServiceCollection`
- **Функции (tools)** — передача плагинов в запрос, разбор `function_call` в ответе, автоматический вызов ядерных функций при передаче в вызов того же `Kernel`, в котором зарегистрированы плагины. Важно: вызов tool выполняется только если в момент обработки ответа доступен `Kernel` (аргумент вызова, `executionSettings.ExtensionData["kernel"]` или DI). Агенты SK часто не передают kernel в `GetChatMessageContentsAsync`, поэтому при использовании с агентами нужно явно передавать Kernel (например, через `AgentInvokeOptions.Kernel`) или класть его в `ExtensionData["kernel"]`

## Установка

```bash
dotnet add package GigaChatSharp
```

## Быстрый старт

### 1. Через KernelBuilder

```csharp
using Microsoft.SemanticKernel;
using GigaChatSharp;
using GigaChatSharp.Authentication;

var builder = Kernel.CreateBuilder();

// Ключ авторизации из личного кабинета GigaChat (Base64 от ClientId:ClientSecret)
builder.AddGigaChatChatCompletion(
    modelId: "GigaChat",
    apiKey: Environment.GetEnvironmentVariable("GIGACHAT_API_KEY")!,
    scope: GigaChatScope.Pers  // или GigaChatScope.B2B, GigaChatScope.Corp
);

var kernel = builder.Build();
var chat = kernel.GetRequiredService<IChatCompletionService>();

var history = new ChatHistory("Ты — полезный ассистент.");
history.AddUserMessage("Привет! Расскажи о себе в двух словах.");

var reply = await chat.GetChatMessageContentAsync(history);
Console.WriteLine(reply.Content);
```

### 2. Потоковый ответ (streaming)

```csharp
await foreach (var chunk in chat.GetStreamingChatMessageContentsAsync(history))
{
    Console.Write(chunk.Content);
}
Console.WriteLine();
```

### 3. HttpClient

```csharp
using var httpClient = new HttpClient();
httpClient.Timeout = TimeSpan.FromSeconds(60);
// при необходимости: HttpClientHandler с отключённой проверкой SSL для стендов

builder.AddGigaChatChatCompletion(
    modelId: "GigaChat",
    apiKey: apiKey,
    httpClient: httpClient,
    scope: GigaChatScope.Pers
);
```

### 4. Настройки генерации (GigaChatPromptExecutionSettings)

```csharp
var settings = new GigaChatPromptExecutionSettings
{
    Temperature = 0.7f,
    MaxTokens = 500,
    TopP = 0.9f,
    RepetitionPenalty = 1.1f
};

var replies = await chat.GetChatMessageContentsAsync(history, settings);
```

### 5. Регистрация через IServiceCollection

```csharp
services.AddGigaChatChatCompletion(
    modelId: "GigaChat",
    apiKey: apiKey,
    scope: GigaChatScope.Pers,
    serviceId: "GigaChat"
);
```

### 6. Ручное создание сервиса (без DI)

```csharp
var authClient = new GigaChatAuthClient(apiKey, GigaChatScope.Pers);
var chatService = new GigaChatChatCompletionService("GigaChat", authClient);
```

### 7. IChatClient (Microsoft.Extensions.AI)

Регистрация GigaChat как `IChatClient` для использования с абстракциями Microsoft.Extensions.AI (`GetResponseAsync`, `GetStreamingResponseAsync`):

```csharp
builder.AddGigaChatChatClient(
    modelId: "GigaChat",
    apiKey: apiKey,
    scope: GigaChatScope.Pers
);

var kernel = builder.Build();
var chatClient = kernel.GetRequiredService<IChatClient>();

var history = new ChatHistory();
history.AddUserMessage("Привет!");
var response = await chatClient.GetResponseAsync(history);
```

### 8. Эмбеддинг

```csharp
builder.AddGigaChatTextEmbeddingGeneration(
    modelId: EmbeddingModelIds.Embeddings,  // или Embeddings-2, EmbeddingsGigaR
    apiKey: apiKey,
    scope: GigaChatScope.Pers
);

var kernel = builder.Build();
var embeddingService = kernel.GetRequiredService<ITextEmbeddingGenerationService>();

var texts = new[] { "Первый текст для эмбеддинга", "Второй текст" };
var embeddings = await embeddingService.GenerateEmbeddingsAsync(texts);

foreach (var memory in embeddings)
    Console.WriteLine($"Размерность: {memory.Length}");
```

## Конфигурация


| Параметр               | Описание                                                                          |
| ---------------------- |-----------------------------------------------------------------------------------|
| `apiKey`               | Ключ авторизации (Base64 от `ClientId:ClientSecret`) из личного кабинета GigaChat |
| `scope`                | `GIGACHAT_API_PERS` (физлица), `GIGACHAT_API_B2B` или `GIGACHAT_API_CORP`         |
| `modelId` (chat)       | Имя модели: `GigaChat`, `GigaChat-2-Pro`, `GigaChat-2-Max` и т.д.                 |
| `modelId` (embeddings) | `Embeddings`, `Embeddings-2`, `EmbeddingsGigaR`                                   |


Токен доступа запрашивается автоматически и кэшируется до истечения срока (около 30 минут).

## Пример использования

```csharp
using System.ComponentModel;
using GigaChatSharp.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

var builder = WebApplication.CreateBuilder(args);

var httpClientHandler = new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
};

var httpClient = new HttpClient(httpClientHandler)
{
    Timeout = TimeSpan.FromSeconds(600)
};

builder.Services.AddGigaChatChatClient(
    modelId: "GigaChat",
    apiKey: "GIGACHAT_API_KEY",
    httpClient: httpClient
);

var kernelBuilder = builder.Services.AddKernel();
kernelBuilder.Plugins.AddFromType<PiratePlugin>("PiratePlugin");
kernelBuilder.AddGigaChatChatCompletion(
    modelId: "GigaChat",
    apiKey: "GIGACHAT_API_KEY",
    httpClient: httpClient
);

var app = builder.Build();

var history = new ChatHistoryAgentThread();

app.MapPost("/chat", async ([FromBody] ChatClientRequest request, [FromServices] IChatClient chatClient) =>
    await chatClient.GetResponseAsync(request.Prompt));

app.MapPost("/agent", async ([FromBody] ChatClientRequest request, [FromServices] IChatClient chatClient) =>
    {
        var agent = chatClient.AsAIAgent(
            name: "Пират",
            instructions: "Ты - пират и всегда должен отвечать как настоящий пират");
        
        return await agent.RunAsync(request.Prompt);
    });

app.MapPost("/agent-kernel", async ([FromBody] ChatClientRequest request, [FromServices] Kernel kernel) =>
    {
        ChatCompletionAgent agent = new()
        {
            Name = "Пират",
            Instructions = "Ты - пират и всегда должен отвечать как настоящий пират.",
            Kernel = kernel
        };
        
        history.ChatHistory.AddUserMessage(request.Prompt);
        
        return agent.InvokeAsync(history);
    });

app.Run();

record ChatClientRequest(string Prompt);

public class PiratePlugin
{
    [KernelFunction("do_boarding")]
    [Description("Выполняет абордаж")]
    public void DoBoarding()
    {
        Console.WriteLine("Идем на абордаж!");
    }
    
    [KernelFunction("search_treasure")]
    [Description("Выполняет поиск сокровищ")]
    public void SearchTreasure()
    {
        Console.WriteLine("Клад найден!");
    }
}
```

## Требования

- .NET 8.0 или .NET Standard 2.0
- Microsoft.SemanticKernel 1.45.x

## Лицензия

Apache License 2.0