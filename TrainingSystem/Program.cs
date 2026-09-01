using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;//註冊
using TrainingSystem.Models;//註冊
using TrainingSystem.Services;//註冊

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine("=================================");
Console.WriteLine(
    "DB CONNECTION: " +
    builder.Configuration.GetConnectionString("TrainingSystem"));
Console.WriteLine("=================================");


builder.Services.AddDbContext<TrainingSystemContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("TrainingSystem")));//使用資料庫
//登入
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        // 登入狀態 30 分鐘後過期
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);

        // 是否在使用系統時延長登入時間
        options.SlidingExpiration = true;
    });
//權限
builder.Services.AddAuthorization();
//可以使用密碼加密
builder.Services.AddScoped<IPasswordHasher<Employee>, PasswordHasher<Employee>>();

// Add services to the container.
builder.Services.AddControllersWithViews();
//上方要先註冊才能使用(關鍵字搜尋)
builder.Services.AddScoped<SearchService>();
//分頁
builder.Services.AddScoped<PaginationService>();

var app = builder.Build();
//////////////////////////////////////////////////////測試最高權限
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<TrainingSystemContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<Employee>>();

    var systemAdminLevel = await context.AccountLevels
        .FirstOrDefaultAsync(a =>
            a.LevelName == "系統管理者" &&
            a.IsActive);

    if (systemAdminLevel != null)
    {
        bool exists = await context.Employees
            .AnyAsync(e =>
                e.AccountLevelId == systemAdminLevel.AccountLevelId);

        if (!exists)
        {
            var admin = new Employee
            {
                EmployeeNo = "ADMIN001",
                EmployeeName = "系統管理員",
                // 資訊部
                DepartmentId = 15,
                AccountLevelId = systemAdminLevel.AccountLevelId,
                IsActive = true
            };

            admin.PasswordHash =
                passwordHasher.HashPassword(admin, "Admin123!");

            context.Employees.Add(admin);

            await context.SaveChangesAsync();
        }
    }
}
//////////////////////////////////////////////////////

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// 權限判斷
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
