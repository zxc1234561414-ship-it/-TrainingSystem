
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TrainingSystem.Configurations;
using TrainingSystem.DTOs.SSO;
using TrainingSystem.Models;
using TrainingSystem.Services;
using TrainingSystem.Services.SSO;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// 固定網站使用台灣文化格式及 24 小時制
var cultureInfo = new CultureInfo("zh-TW");

cultureInfo.DateTimeFormat.ShortTimePattern = "HH:mm";
cultureInfo.DateTimeFormat.LongTimePattern = "HH:mm:ss";

CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// ======================================================
// SSO OIDC 設定
// ======================================================

var ssoSettings = builder.Configuration
    .GetSection(SsoOidcOptions.SectionName)
    .Get<SsoOidcOptions>() ?? new SsoOidcOptions();

builder.Services.Configure<SsoOidcOptions>(
    builder.Configuration.GetSection(SsoOidcOptions.SectionName));

// ======================================================
// 資料庫
// ======================================================

builder.Services.AddDbContext<TrainingSystemContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("TrainingSystem")));

// SSO 資料庫（讀取組織部門）
builder.Services.AddDbContext<SsoDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SSO")));
// SSO 部門服務
builder.Services.AddScoped<SsoDepartmentService>();

// ======================================================
// CORS
// ======================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("SSOFrontend", policy =>
    {
        policy
            .WithOrigins(
                "https://sso.jason-auto.com.tw"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ======================================================
// Authentication
// Cookie + 新版 OIDC
// ======================================================

var authentication = builder.Services.AddAuthentication(options =>
{
    // 預設驗證使用 TrainingSystem Cookie
    options.DefaultAuthenticateScheme =
        CookieAuthenticationDefaults.AuthenticationScheme;

    // 登入後使用 TrainingSystem Cookie
    options.DefaultSignInScheme =
        CookieAuthenticationDefaults.AuthenticationScheme;

    // OIDC 啟用時，未登入導向新版 SSO
    // 尚未啟用時，維持原本 Cookie Challenge
    options.DefaultChallengeScheme =
        ssoSettings.Enabled
            ? OpenIdConnectDefaults.AuthenticationScheme
            : CookieAuthenticationDefaults.AuthenticationScheme;
});

// ======================================================
// Cookie Authentication
// ======================================================

authentication.AddCookie(options =>
{
    options.Cookie.Name = "TrainingSystemAuth";


    options.Events.OnValidatePrincipal = async context =>
    { // OIDC Callback 正在建立新的登入狀態，
      // 不要在這個階段再檢查舊 Cookie。
        var requestPath = context.HttpContext.Request.Path.Value ?? "";

        if (!string.IsNullOrWhiteSpace(ssoSettings.CallbackPath) &&
            requestPath.EndsWith(
                ssoSettings.CallbackPath,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        // 只檢查透過 SSO 登入的使用者
        var fromPortal = context.Principal?
            .FindFirst("FromPortal")?.Value;

        if (fromPortal != "true")
            return;

        // 每分鐘檢查一次
        const string lastCheckKey = "SsoLastCheckUtc";

        var now = DateTimeOffset.UtcNow;

        var lastCheckText =
            context.Properties.Items.TryGetValue(
                lastCheckKey, out var value)
                ? value
                : null;

        if (DateTimeOffset.TryParse(
                lastCheckText,
                out var lastCheck) &&
            now - lastCheck < TimeSpan.FromMinutes(1))
        {
            return;
        }

        try
        {
            var services = context.HttpContext.RequestServices;
            var accessToken =
                context.Properties.GetTokenValue("access_token");

            var refreshToken =
                context.Properties.GetTokenValue("refresh_token");

            var expiresAtText =
                context.Properties.GetTokenValue("expires_at");
            // 取得 SSO Session ID
            var sessionId = context.Principal?
                .FindFirst("SsoSessionId")?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
            {
                context.RejectPrincipal();
                return;
            }

            // 取得 Token 管理服務
            var tokenCoordinator = services
                .GetRequiredService<SsoTokenCoordinator>();

            var refreshService = services
                .GetRequiredService<ISsoTokenRefreshService>();

            // 使用 Session ID 鎖定 Token 更新流程
            accessToken = await tokenCoordinator.ExecuteAsync(
                sessionId,
                async state =>
                {
                    // 第一次進入時，使用 Cookie 內的 Token 初始化
                    if (string.IsNullOrWhiteSpace(state.AccessToken))
                    {
                        state.AccessToken = accessToken;
                        state.RefreshToken = refreshToken;

                        if (DateTimeOffset.TryParse(
                            expiresAtText,
                            out var initialExpiry))
                        {
                            state.ExpiresAt = initialExpiry;
                        }
                    }

                    // Access Token 剩餘時間不足 90 秒時刷新
                    bool shouldRefresh =
                        !state.ExpiresAt.HasValue ||
                        state.ExpiresAt.Value <=
                            DateTimeOffset.UtcNow.AddSeconds(90);

                    if (shouldRefresh)
                    {
                        if (string.IsNullOrWhiteSpace(state.RefreshToken))
                        {
                            throw new InvalidOperationException(
                                "SSO Refresh Token 不存在。");
                        }

                        var refreshed = await refreshService.RefreshAsync(
                            state.RefreshToken,
                            context.HttpContext.RequestAborted);

                        if (refreshed == null ||
                            string.IsNullOrWhiteSpace(refreshed.AccessToken) ||
                            string.IsNullOrWhiteSpace(refreshed.RefreshToken))
                        {
                            throw new InvalidOperationException(
                                "SSO Token 更新失敗或未回傳新的 Refresh Token。");
                        }

                        state.AccessToken = refreshed.AccessToken;
                        state.RefreshToken = refreshed.RefreshToken;

                        state.ExpiresAt = DateTimeOffset.UtcNow
                            .AddSeconds(refreshed.ExpiresIn);
                    }

                    // 將最新 Token 寫回目前 Cookie Properties
                    context.Properties.UpdateTokenValue(
                        "access_token",
                        state.AccessToken!);

                    context.Properties.UpdateTokenValue(
                        "refresh_token",
                        state.RefreshToken!);

                    context.Properties.UpdateTokenValue(
                        "expires_at",
                        state.ExpiresAt!.Value.ToString("O"));

                    return state.AccessToken!;
                });

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                context.RejectPrincipal();
                return;
            }

          

            var introspectionService =
                services.GetRequiredService<ISsoIntrospectionService>();

            // 確認目前 Token 狀態
            var result =
                await introspectionService.IntrospectAsync(
                    accessToken,
                    context.HttpContext.RequestAborted);

            // Session 無效或失去教育訓練系統權限
            if (!introspectionService.IsAuthorizedForTraining(result))
            {
                context.RejectPrincipal();
                return;
            }

           
            var employeeNo =
                context.Principal?.FindFirst("EmployeeNo")?.Value;

            if (string.IsNullOrWhiteSpace(employeeNo) ||
                !string.Equals(
                    employeeNo,
                    result.UserName,
                    StringComparison.OrdinalIgnoreCase))
            {
                context.RejectPrincipal();
                return;
            }

            var roleNames = (result.Roles ?? new List<SsoRoleInfo>())
                .Where(r => !string.IsNullOrWhiteSpace(r.Name))
                .Select(r => r.Name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);


            int targetAccountLevelId;

            if (roleNames.Any(r => r.Contains("系統管理員")))
            {
                targetAccountLevelId = 3;
            }
            else if (roleNames.Contains("人資"))
            {
                targetAccountLevelId = 2;
            }
            else
            {
                targetAccountLevelId = 1;
            }

            var db = services.GetRequiredService<TrainingSystemContext>();

            var employee = await db.Employees
                .Include(e => e.AccountLevel)
                .FirstOrDefaultAsync(e => e.EmployeeNo == employeeNo);

            if (employee == null || !employee.IsActive)
            {
                context.RejectPrincipal();
                return;
            }

            var targetLevel = await db.AccountLevels
                .FirstOrDefaultAsync(a =>
                    a.AccountLevelId == targetAccountLevelId &&
                    a.IsActive);

            if (targetLevel == null)
            {
                context.RejectPrincipal();
                return;
            }

            // 更新資料庫角色
            if (employee.AccountLevelId != targetAccountLevelId)
            {
                employee.AccountLevelId = targetAccountLevelId;

                await db.SaveChangesAsync(
                    context.HttpContext.RequestAborted);
            }

            // 更新 Cookie Claims
            var identity = context.Principal?.Identity as ClaimsIdentity;

            if (identity == null)
            {
                context.RejectPrincipal();
                return;
            }

            foreach (var claim in identity
                .FindAll(ClaimTypes.Role).ToList())
            {
                identity.RemoveClaim(claim);
            }

            identity.AddClaim(new Claim(
                ClaimTypes.Role,
                targetLevel.LevelName));

            // 記錄本次檢查時間
            context.Properties.Items[lastCheckKey] =
                now.ToString("O");

            context.ShouldRenew = true;
        }
        catch (Exception ex)
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("TrainingSystem.SSO");

            logger.LogError(ex, "SSO 定期權限檢查失敗。");

            // 暫時不更新 Cookie，避免網路錯誤造成錯誤降權
            // 後續會加入明確的服務異常處理
        }
    };


    options.LoginPath = "/Account/Login";

    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);

    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;

    options.Cookie.SameSite =
        SameSiteMode.None;

    // Cookie Challenge 時的舊入口網導向
    // OIDC 啟用後，預設 Challenge 會直接使用 OIDC
    options.Events.OnRedirectToLogin = context =>
    {
        var configuration =
            context.HttpContext.RequestServices
                .GetRequiredService<IConfiguration>();

        var portalUrl =
            configuration["FrontendSettings:PortalUrl"];

        if (string.IsNullOrWhiteSpace(portalUrl))
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        }

        var returnUrl =
            context.Request.PathBase +
            context.Request.Path +
            context.Request.QueryString;

        var redirectUrl =
            $"{portalUrl}?returnUrl={Uri.EscapeDataString(returnUrl)}";

        context.Response.Redirect(redirectUrl);

        return Task.CompletedTask;
    };
});

// ======================================================
// 新版 OIDC Authentication
// ======================================================

if (ssoSettings.Enabled)
{
    if (string.IsNullOrWhiteSpace(ssoSettings.Authority) ||
        string.IsNullOrWhiteSpace(ssoSettings.ClientId) ||
        string.IsNullOrWhiteSpace(ssoSettings.ClientSecret))
    {
        throw new InvalidOperationException(
            "SsoOidc 已啟用，但 Authority、ClientId 或 ClientSecret 尚未設定。");
    }

    authentication.AddOpenIdConnect(
        OpenIdConnectDefaults.AuthenticationScheme,
        options =>
        {
            // OIDC 登入成功後，建立 TrainingSystem Cookie
            options.SignInScheme =
                CookieAuthenticationDefaults.AuthenticationScheme;

            options.Authority = ssoSettings.Authority;

            options.ClientId = ssoSettings.ClientId;

            options.ClientSecret = ssoSettings.ClientSecret;

            options.CallbackPath = ssoSettings.CallbackPath;

            // Authorization Code + PKCE
            options.ResponseType = "code";

            options.UsePkce = true;

            // 暫時保存 Token，後續供 Introspection 流程使用
            options.SaveTokens = true;

            // 接收 Token Endpoint 回傳的 Access Token
            options.Events.OnTokenResponseReceived = context =>
            {
                var accessToken = context.TokenEndpointResponse?.AccessToken;

                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    context.Properties.Items["SsoAccessToken"] = accessToken;
                }

                return Task.CompletedTask;
            };

            // OIDC Token 驗證成功後，再向 SSO 確認目前 Session 與權限
            options.Events.OnTokenValidated = async context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("TrainingSystem.SSO");

                try
                {
                    // 取得前一個事件暫存的 Access Token
                    if (!context.Properties.Items.TryGetValue(
                            "SsoAccessToken",
                            out var accessToken) ||
                        string.IsNullOrWhiteSpace(accessToken))
                    {
                        context.Fail("無法取得 SSO Access Token。");
                        return;
                    }

                    // 取得 Introspection Service
                    var introspectionService =
                        context.HttpContext.RequestServices
                            .GetRequiredService<ISsoIntrospectionService>();

                    // 呼叫 SSO Provider
                    var result =
                        await introspectionService.IntrospectAsync(
                            accessToken,
                            context.HttpContext.RequestAborted);
                    logger.LogWarning(
    "SSO 回傳資料：Active={Active}, UserName={UserName}, Permissions={Permissions}, Roles={Roles}",
    result?.Active,
    result?.UserName,
    string.Join(", ", result?.Permissions ?? new List<string>()),
    string.Join(", ", result?.Roles?.Select(r => $"{r.Id}:{r.Name}")
        ?? Enumerable.Empty<string>())
);
                    logger.LogWarning(
    "SSO 部門回傳：EmployeeNo={EmployeeNo}, Department={Department}",
    result?.UserName,
    result?.Department ?? "(NULL)");

                    // 確認 Token 有效且具有教育訓練系統權限
                    if (!introspectionService.IsAuthorizedForTraining(result))
                    {
                        context.Fail("SSO 登入失敗或沒有教育訓練系統權限。");
                        return;
                    }

                    // 確認 SSO 有回傳使用者帳號
                    if (string.IsNullOrWhiteSpace(result?.UserName))
                    {
                        context.Fail("SSO 沒有提供使用者帳號。");
                        return;
                    }

                    // 取得 TrainingSystem 資料庫
                    var dbContext =
                        context.HttpContext.RequestServices
                            .GetRequiredService<TrainingSystemContext>();


                    // ======================================================
                    // 1. 確認 SSO 使用者資料
                    // ======================================================

                    //if (string.IsNullOrWhiteSpace(result?.UserName))
                    //{
                    //    context.Fail("SSO 沒有提供使用者帳號。");
                    //    return;
                    //}

                    // SessionId 必須存在，否則後續 Cookie 驗證會拒絕登入
                    if (string.IsNullOrWhiteSpace(result.SessionId))
                    {
                        logger.LogError(
                            "SSO 未提供有效 SessionId。EmployeeNo={EmployeeNo}",
                            result.UserName);

                        context.Fail("SSO 未提供有效的 Session ID。");
                        return;
                    }

                    // ======================================================
                    // 2. 取得 SSO 角色
                    // ======================================================


                    var roleNames = (result.Roles ?? new List<SsoRoleInfo>())
                        .Where(r => !string.IsNullOrWhiteSpace(r.Name))
                        .Select(r => r.Name.Trim())
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);



                    // ======================================================
                    // 3. SSO 角色映射 TrainingSystem AccountLevel
                    // ======================================================

                    // 預設一般員工
                    int targetAccountLevelId = 1;

                    // 系統管理員優先
                    if (roleNames.Contains("系統管理員"))
                    {
                        targetAccountLevelId = 3;
                    }
                    // 其次人資
                    else if (roleNames.Contains("人資"))
                    {
                        targetAccountLevelId = 2;
                    }

                    logger.LogInformation(
                        "SSO 角色映射：EmployeeNo={EmployeeNo}, AccountLevelId={AccountLevelId}",
                        result.UserName,
                        targetAccountLevelId);

                    // ======================================================
                    // 4. 確認 TrainingSystem 目標角色存在
                    // ======================================================

                    var targetAccountLevel = await dbContext.AccountLevels
                        .FirstOrDefaultAsync(a =>
                            a.AccountLevelId == targetAccountLevelId &&
                            a.IsActive);

                    if (targetAccountLevel == null)
                    {
                        context.Fail("找不到有效的教育訓練系統帳號等級。");
                        return;
                    }

                    // ======================================================
                    // 5. 查詢 TrainingSystem 員工資料
                    // ======================================================

                    var employeeNo = result.UserName.Trim();

                    // ======================================================
                    // 比對 TrainingSystem 本地部門
                    // 如果不存在，自動建立部門
                    // ======================================================

                    int? targetDepartmentId = null;

                    if (!string.IsNullOrWhiteSpace(result.Department))
                    {
                        var departmentName = result.Department.Trim();

                        // 查詢是否已有相同部門（包含停用部門）
                        var department = await dbContext.Departments
                            .FirstOrDefaultAsync(
                                d => d.DepartmentName == departmentName,
                                context.HttpContext.RequestAborted);

                        if (department != null)
                        {
                            if (department.IsActive)
                            {
                                // 已存在且啟用，直接使用原本的 ID
                                targetDepartmentId = department.DepartmentId;

                                logger.LogInformation(
                                    "使用既有部門。Department={Department}, DepartmentId={DepartmentId}",
                                    departmentName,
                                    targetDepartmentId);
                            }
                            else
                            {
                                // 已存在但停用，不自動重新啟用
                                logger.LogWarning(
                                    "SSO 部門已存在但在教育訓練系統中停用。Department={Department}",
                                    departmentName);
                            }
                        }
                        else
                        {
                            // 不存在，自動新增部門
                            department = new Department
                            {
                                DepartmentName = departmentName,
                                IsActive = true
                            };

                            dbContext.Departments.Add(department);

                            await dbContext.SaveChangesAsync(
                                context.HttpContext.RequestAborted);

                            targetDepartmentId = department.DepartmentId;

                            logger.LogInformation(
                                "自動建立教育訓練部門成功。Department={Department}, DepartmentId={DepartmentId}",
                                departmentName,
                                targetDepartmentId);
                        }
                    }
                    else
                    {
                        logger.LogWarning(
                            "SSO 沒有提供部門名稱。EmployeeNo={EmployeeNo}",
                            employeeNo);
                    }


                    var employee = await dbContext.Employees
                        .Include(e => e.AccountLevel)
                        .FirstOrDefaultAsync(e =>
                            e.EmployeeNo == employeeNo);

                    // ======================================================
                    // 6. 首次登入：自動建立員工資料
                    // ======================================================

                    if (employee == null)
                    {
                        logger.LogInformation(
                            "首次登入教育訓練系統，準備建立員工資料。EmployeeNo={EmployeeNo}",
                            employeeNo);

                        employee = new Employee
                        {
                            EmployeeNo = employeeNo,

                            EmployeeName = !string.IsNullOrWhiteSpace(result.Name)
                                ? result.Name.Trim()
                                : employeeNo,

                            // SSO 比對部門資料
                            DepartmentId = targetDepartmentId,

                            AccountLevelId = targetAccountLevelId,

                            // 使用 SSO 登入，不需要設定本地密碼
                            PasswordHash = null,

                            IsActive = true,

                            CreatedAt = DateTime.Now,

                            AccountLevel = targetAccountLevel
                        };

                        dbContext.Employees.Add(employee);

                        await dbContext.SaveChangesAsync(
                            context.HttpContext.RequestAborted);

                        logger.LogInformation(
                            "首次登入員工資料建立成功。EmployeeNo={EmployeeNo}, EmployeeId={EmployeeId}",
                            employee.EmployeeNo,
                            employee.EmployeeId);
                    }
                    else
                    {
                        // ======================================================
                        // 7. 已存在帳號：確認是否啟用
                        // ======================================================

                        if (!employee.IsActive)
                        {
                            logger.LogWarning(
                                "員工帳號已停用，拒絕登入。EmployeeNo={EmployeeNo}",
                                employee.EmployeeNo);

                            context.Fail("此員工在教育訓練系統中的帳號目前已停用。");
                            return;
                        }

                        // ======================================================
                        // 8. 同步最新角色與部門
                        // ======================================================

                        bool accountLevelChanged =
                            employee.AccountLevelId != targetAccountLevelId;

                        bool departmentChanged =
                        targetDepartmentId.HasValue &&
                        employee.DepartmentId != targetDepartmentId;

                        // 同步角色
                        if (accountLevelChanged)
                        {
                            employee.AccountLevelId = targetAccountLevelId;
                        }

                        // 同步部門
                        if (departmentChanged)
                        {
                            employee.DepartmentId = targetDepartmentId;
                        }

                        // 有任何資料變動才儲存
                        if (accountLevelChanged || departmentChanged)
                        {
                            await dbContext.SaveChangesAsync(
                                context.HttpContext.RequestAborted);

                            logger.LogInformation(
                                "員工資料同步成功。EmployeeNo={EmployeeNo}, AccountLevelId={AccountLevelId}, DepartmentId={DepartmentId}",
                                employee.EmployeeNo,
                                employee.AccountLevelId,
                                employee.DepartmentId);
                        }

                        employee.AccountLevel = targetAccountLevel;
                    }


                    // 建立 TrainingSystem 原本使用的 Claims
                    var claims = new List<Claim>
{
    new Claim(
        ClaimTypes.NameIdentifier,
        employee.EmployeeId.ToString()),

    new Claim(
        ClaimTypes.Name,
        employee.EmployeeName),

    new Claim(
        ClaimTypes.Role,
        employee.AccountLevel.LevelName),

  new Claim("EmployeeNo", employee.EmployeeNo),

new Claim("FromPortal", "true"),

new Claim("SsoSessionId", result.SessionId ?? "")
};

                    // 建立新的登入身分
                    var identity = new ClaimsIdentity(
                        claims,
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        ClaimTypes.Name,
                        ClaimTypes.Role);

                    // 替換 OIDC 原始身分
                    context.Principal = new ClaimsPrincipal(identity);

                    context.Properties.Items.Remove("SsoAccessToken");

                    // 記錄入口網登入狀態
                    context.HttpContext.Session.SetString("FromPortal", "true");
                }
                catch (OperationCanceledException ex)
     when (context.HttpContext.RequestAborted.IsCancellationRequested)
                {
                    logger.LogWarning(
                        ex,
                        "SSO OnTokenValidated 請求遭到中止。RequestId={RequestId}",
                        context.HttpContext.TraceIdentifier);

                    context.Fail("登入請求已中止，請重新登入。");
                }
                catch (OperationCanceledException ex)
                {
                    logger.LogError(
                        ex,
                        "SSO Introspection 請求逾時或遭到取消。");

                    context.Fail("SSO 權限驗證逾時，請稍後重新登入。");
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "SSO OnTokenValidated 執行失敗。");

                    context.Fail("SSO 權限驗證服務目前無法使用。");
                }
            };

            // 清除預設 Scope
            options.Scope.Clear();

            // OIDC 身分驗證
            options.Scope.Add("openid");

            // 取得使用者基本資料
            options.Scope.Add("profile");

            // 要求 SSO 核發 Refresh Token
            options.Scope.Add("offline_access");

            options.GetClaimsFromUserInfoEndpoint = false;

            // 正式環境必須使用 HTTPS Metadata
            options.RequireHttpsMetadata = true;
        });
}

// ======================================================
// Authorization
// ======================================================

builder.Services.AddAuthorization();

// ======================================================
// Password Hash
// ======================================================

builder.Services.AddScoped<
    IPasswordHasher<Employee>,
    PasswordHasher<Employee>
>();

// ======================================================
// MVC
// ======================================================

builder.Services.AddControllersWithViews();

// ======================================================
// Session
// ======================================================

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);

    options.Cookie.Name = "TrainingSystemSession";

    options.Cookie.HttpOnly = true;

    options.Cookie.IsEssential = true;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;

    options.Cookie.SameSite =
        SameSiteMode.None;
});



// ======================================================
// SearchService
// ======================================================

builder.Services.AddScoped<SearchService>();

// ======================================================
// PaginationService
// ======================================================

builder.Services.AddScoped<PaginationService>();

// ======================================================
// SSO Token Introspection Service
// ======================================================

builder.Services.AddHttpClient<
    ISsoIntrospectionService,
    SsoIntrospectionService>();

// SSO Token Revoke Service
builder.Services.AddHttpClient<
    ISsoRevokeService,
    SsoRevokeService>();

builder.Services.AddHttpClient<ISsoTokenRefreshService, SsoTokenRefreshService>();

builder.Services.AddSingleton<SsoTokenCoordinator>();

// ======================================================
// 建立應用程式
// ======================================================

var app = builder.Build();

// ======================================================
// 建立預設系統管理員
// ======================================================

using (var scope = app.Services.CreateScope())
{
    var context =
        scope.ServiceProvider
            .GetRequiredService<TrainingSystemContext>();

    var passwordHasher =
        scope.ServiceProvider
            .GetRequiredService<
                IPasswordHasher<Employee>
            >();

    // 找「系統管理者」
    var systemAdminLevel =
        await context.AccountLevels
            .FirstOrDefaultAsync(a =>
                a.LevelName == "系統管理者" &&
                a.IsActive);

    // 找「資訊部」
    var informationDepartment =
        await context.Departments
            .FirstOrDefaultAsync(d =>
                d.DepartmentName == "資訊部" &&
                d.IsActive);

    // 確認資料存在
    if (systemAdminLevel != null &&
        informationDepartment != null)
    {
        // 確認 ADMIN001 是否已經存在
        bool exists =
            await context.Employees
                .AnyAsync(e =>
                    e.EmployeeNo == "ADMIN001");

        // 不存在才建立
        if (!exists)
        {
            var admin = new Employee
            {
                EmployeeNo = "ADMIN001",

                EmployeeName = "系統管理員",

                DepartmentId =
                    informationDepartment.DepartmentId,

                AccountLevelId =
                    systemAdminLevel.AccountLevelId,

                IsActive = true
            };

            // 密碼 Hash
            admin.PasswordHash =
                passwordHasher.HashPassword(
                    admin,
                    "Admin123!"
                );

            context.Employees.Add(admin);

            await context.SaveChangesAsync();
        }
    }
}

// ======================================================
// HTTP Request Pipeline
// ======================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

// ======================================================
// HTTPS
// ======================================================

// app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// ======================================================
// Session
// ======================================================

app.UseSession();

// ======================================================
// CORS
// ======================================================

app.UseCors("SSOFrontend");

// ======================================================
// Authentication
// ======================================================

app.UseAuthentication();

// ======================================================
// Authorization
// ======================================================

app.UseAuthorization();

// ======================================================
// Static Assets
// ======================================================

app.MapStaticAssets();

// ======================================================
// MVC Route
// ======================================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
)
.WithStaticAssets();



app.Run();
