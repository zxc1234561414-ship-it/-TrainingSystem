
using System.Net.Http.Json;
using System.Text.Json;
using TrainingSystem.Configurations;
using TrainingSystem.DTOs.SSO;
using Microsoft.Extensions.Options;

namespace TrainingSystem.Services.SSO;

public interface ISsoIntrospectionService
{
    Task<SsoIntrospectionResponse?> IntrospectAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    bool IsAuthorizedForTraining(
        SsoIntrospectionResponse? response);
}

public sealed class SsoIntrospectionService : ISsoIntrospectionService
{
    private readonly HttpClient _httpClient;
    private readonly SsoOidcOptions _options;

    public SsoIntrospectionService(
        HttpClient httpClient,
        IOptions<SsoOidcOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    // 呼叫 SSO Provider Introspection
    public async Task<SsoIntrospectionResponse?> IntrospectAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            return null;

        if (string.IsNullOrWhiteSpace(_options.IntrospectionEndpoint) ||
            string.IsNullOrWhiteSpace(_options.ClientId) ||
            string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new InvalidOperationException(
                "SSO Introspection 設定不完整。");
        }

        var form = new Dictionary<string, string>
        {
            ["token"] = accessToken,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        using var response = await _httpClient.PostAsync(
            _options.IntrospectionEndpoint,
            new FormUrlEncodedContent(form),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"SSO Introspection 呼叫失敗，HTTP {(int)response.StatusCode}。");
        }

        var json = await response.Content.ReadAsStringAsync(
      cancellationToken);

        Console.WriteLine("===== SSO Introspection 原始回應 =====");
        Console.WriteLine(json);
        Console.WriteLine("=====================================");

        return JsonSerializer.Deserialize<SsoIntrospectionResponse>(
            json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    // 判斷是否可以進入教育訓練系統

    public bool IsAuthorizedForTraining(
        SsoIntrospectionResponse? response)
    {
        // 必須取得有效的 SSO 回應
        if (response == null)
            return false;

        // 使用者必須處於啟用狀態
        if (!response.Active)
            return false;

        // 方案 B：不再要求 pages.training
        // 角色映射由 TrainingSystem 自己處理
        return true;
    }

}
