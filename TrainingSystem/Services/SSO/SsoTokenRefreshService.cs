using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TrainingSystem.Configurations;
using TrainingSystem.DTOs.SSO;
using Microsoft.Extensions.Options;

namespace TrainingSystem.Services.SSO;

public interface ISsoTokenRefreshService
{
    Task<SsoTokenRefreshResponse?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}

public sealed class SsoTokenRefreshService : ISsoTokenRefreshService
{
    private readonly HttpClient _httpClient;
    private readonly SsoOidcOptions _options;

    public SsoTokenRefreshService(
        HttpClient httpClient,
        IOptions<SsoOidcOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    /// <summary>
    /// 使用 Refresh Token 向 SSO 取得新的 Token。
    /// </summary>
    public async Task<SsoTokenRefreshResponse?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        if (string.IsNullOrWhiteSpace(_options.TokenEndpoint) ||
            string.IsNullOrWhiteSpace(_options.ClientId) ||
            string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException(
                "SSO Token 更新設定不完整。");
        }

        // 使用 HTTP Basic Authentication 驗證 SSO Client。
        var credentials = $"{_options.ClientId}:{_options.ClientSecret}";
        var encodedCredentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(credentials));

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            _options.TokenEndpoint);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Basic", encodedCredentials);

        // SSO Refresh Token API 要求的表單資料。
        request.Content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken
            });

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"SSO Token 更新失敗，HTTP {(int)response.StatusCode}。");
        }

        return await response.Content.ReadFromJsonAsync<SsoTokenRefreshResponse>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            cancellationToken);
    }
}