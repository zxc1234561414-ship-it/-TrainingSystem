namespace TrainingSystem.Configurations
{
    public sealed class SsoOidcOptions
    {
        public const string SectionName = "SsoOidc";

        // 是否啟用 OIDC 登入
        public bool Enabled { get; set; } = false;

        // SSO Provider 的 Issuer / Authority
        public string Authority { get; set; } = "";

        // SSO Provider 配發的 Client ID
        public string ClientId { get; set; } = "";

        // SSO Provider 配發的 Client Secret
        public string ClientSecret { get; set; } = "";

        // OIDC 登入完成後的回呼路徑
        public string CallbackPath { get; set; } = "/signin-oidc";

        // Token Introspection API
        public string IntrospectionEndpoint { get; set; } = "";

        // SSO Token 更新 API
        public string TokenEndpoint { get; set; } = "";

        public string RevokeEndpoint { get; set; } = "";

        // 進入教育訓練系統所需的權限
        public string RequiredPermission { get; set; } = "pages.training";
    }
}