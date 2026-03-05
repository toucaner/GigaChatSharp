using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GigaChatSharp.Authentication;

/// <summary>
/// Obtains and caches GigaChat OAuth access tokens.
/// Token is valid for 30 minutes (API returns expires_at). Token endpoint allows up to 10 requests per second;
/// we minimize requests by caching and serializing refresh with a lock.
/// </summary>
public sealed class GigaChatAuthClient
{
    private const string DefaultAuthUrl = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";

    /// <summary>Refresh token this many milliseconds before server expiry (30 min validity).</summary>
    private const long RefreshBeforeExpiryMs = 60_000; // 1 minute

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _scope;
    private readonly string _authUrl;
    private string? _accessToken;
    private long _expiresAt; // milliseconds, unix timestamp
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Creates a new auth client.
    /// </summary>
    /// <param name="apiKey">Base64-encoded "ClientId:ClientSecret" (authorization key from GigaChat cabinet).</param>
    /// <param name="scope">Scope, e.g. <see cref="GigaChatScope.Pers"/>.</param>
    /// <param name="httpClient">Optional HTTP client (e.g. for custom handlers).</param>
    /// <param name="authUrl">Optional OAuth endpoint URL.</param>
    public GigaChatAuthClient(
        string apiKey,
        string scope = GigaChatScope.Pers,
        HttpClient? httpClient = null,
        string? authUrl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        _apiKey = apiKey.Trim();
        _scope = scope;
        _authUrl = authUrl ?? DefaultAuthUrl;
        _httpClient = httpClient ?? new HttpClient();
    }

    /// <summary>
    /// Gets a valid access token, refreshing if necessary.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Bearer access token.</returns>
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Use cache if token is still valid (API: 30 min; we refresh RefreshBeforeExpiryMs before expiry).
            // Single lock ensures only one token request at a time, so we stay under 10 req/s limit.
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_accessToken is not null && _expiresAt > nowMs + RefreshBeforeExpiryMs)
                return _accessToken;

            var request = new HttpRequestMessage(HttpMethod.Post, _authUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _apiKey);
            request.Headers.Add("RqUID", Guid.NewGuid().ToString());
            request.Content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["scope"] = _scope
                });

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var tokenResponse = JsonSerializer.Deserialize<GigaChatTokenResponse>(json, JsonOptions);
            if (tokenResponse is null || string.IsNullOrEmpty(tokenResponse.AccessToken))
                throw new InvalidOperationException("Invalid token response from GigaChat OAuth.");

            _accessToken = tokenResponse.AccessToken;
            _expiresAt = tokenResponse.ExpiresAt;
            return _accessToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Invalidates the cached token so the next call will request a new one.
    /// </summary>
    public void InvalidateToken()
    {
        _accessToken = null;
        _expiresAt = 0;
    }
}
