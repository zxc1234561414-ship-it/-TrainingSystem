
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TrainingSystem.DTOs.SSO;

/// <summary>
/// SSO Introspection API 回傳的資料模型。
/// 用來接收 SSO 使用者登入狀態、權限及角色資訊。
/// </summary>
public sealed class SsoIntrospectionResponse
{
    /// <summary>
    /// SSO Session 是否有效。
    /// true：有效；false：無效。
    /// </summary>
    [JsonPropertyName("active")]
    public bool Active { get; set; }

    /// <summary>
    /// 使用者目前擁有的有效頁面權限。
    /// 例如：pages.training。
    /// </summary>
    [JsonPropertyName("permissions")]
    public List<string> Permissions { get; set; } = new();

    /// <summary>
    /// 使用者目前被指派的有效角色清單。
    /// 一位使用者可以同時擁有多個角色。
    /// </summary>
    [JsonPropertyName("roles")]
    public List<SsoRoleInfo> Roles { get; set; } = new();

    /// <summary>
    /// SSO Session ID，用來識別目前的登入 Session。
    /// </summary>
    [JsonPropertyName("sid")]
    public string? SessionId { get; set; }

    /// <summary>
    /// 使用者完成身分驗證的時間。
    /// 使用 Unix Timestamp 格式。
    /// </summary>
    [JsonPropertyName("auth_time")]
    public long? AuthTime { get; set; }

    /// <summary>
    /// SSO Session 到期時間。
    /// 暫時保留原始 JSON 格式，避免回傳型別不同造成反序列化錯誤。
    /// </summary>
    [JsonPropertyName("session_expires_at")]
    public JsonElement SessionExpiresAt { get; set; }

    /// <summary>
    /// 使用者帳號，後續用來對應 TrainingSystem 的 EmployeeNo。
    /// </summary>
    [JsonPropertyName("username")]
    public string? UserName { get; set; }

    /// <summary>
    /// 使用者姓名。
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    /// <summary>
    /// 使用者在 SSO 的部門名稱。
    /// 用來比對 TrainingSystem 自己的 Departments 資料表。
    /// </summary>
    [JsonPropertyName("department")]
    public string? Department { get; set; }
}

/// <summary>
/// SSO 回傳的單一角色資訊。
/// </summary>
public sealed class SsoRoleInfo
{
    /// <summary>
    /// SSO 角色資料表中的角色 ID。
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// 角色名稱。
    /// 例如：系統管理員、人資。
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>
    /// 角色系統識別碼。
    /// 可能為 null，因此目前角色對應先以 Name 判斷。
    /// </summary>
    [JsonPropertyName("systemKey")]
    public string? SystemKey { get; set; }
}
