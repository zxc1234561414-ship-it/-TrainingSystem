using System.Net.Http.Json;
using TrainingSystem.Configurations;
using Microsoft.Extensions.Options;

namespace TrainingSystem.Services.SSO;

public interface ISsoRevokeService
{
    Task<bool> RevokeAsync(
        string token,
        string tokenTypeHint,
        CancellationToken cancellationToken = default);
}

public sealed class SsoRevokeService : ISsoRevokeService
{
    private readonly HttpClient _httpClient;
    private readonly SsoOidcOptions _options;

    public SsoRevokeService(
        HttpClient httpClient,
        IOptions<SsoOidcOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<bool> RevokeAsync(
        string token,
        string tokenTypeHint,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        if (string.IsNullOrWhiteSpace(_options.RevokeEndpoint) ||
            string.IsNullOrWhiteSpace(_options.ClientId) ||
            string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException(
                "SSO Revoke 設定不完整。");
        }

        var form = new Dictionary<string, string>
        {
            ["token"] = token,
            ["token_type_hint"] = tokenTypeHint,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        using var response = await _httpClient.PostAsync(
            _options.RevokeEndpoint,
            new FormUrlEncodedContent(form),
            cancellationToken);

        return response.IsSuccessStatusCode;
    }
}