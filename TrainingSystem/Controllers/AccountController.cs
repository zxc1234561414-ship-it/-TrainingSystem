using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using TrainingSystem.Models;

namespace TrainingSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly TrainingSystemContext _context;
        //註冊帳號和登入
        // 使用密碼 Hash
        private readonly IPasswordHasher<Employee> _passwordHasher;

        public AccountController(
            TrainingSystemContext context,
            IPasswordHasher<Employee> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }


        // =========================
        // Register
        // =========================

        // GET: Account/Register
        public async Task<IActionResult> Register()
        {
            var departments = await _context.Departments
                .Where(d => d.IsActive)
                .ToListAsync();

            ViewBag.Departments = departments;

            return View();
        }


        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string employeeNo,
            string employeeName,
            int departmentId,
            string password,
            string confirmPassword)
        {
            // 1. 檢查員工編號是否已存在
            bool employeeExists = await _context.Employees
                .AnyAsync(e => e.EmployeeNo == employeeNo);

            if (employeeExists)
            {
                ModelState.AddModelError(
                    "EmployeeNo",
                    "這個員工編號已經存在。");
            }


            // 2. 檢查密碼
            if (password != confirmPassword)
            {
                ModelState.AddModelError(
                    "Password",
                    "兩次輸入的密碼不一致。");
            }


            // 3. 檢查部門
            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.DepartmentId == departmentId &&
                    d.IsActive);

            if (department == null)
            {
                ModelState.AddModelError(
                    "DepartmentId",
                    "請選擇有效的部門。");
            }


            // 驗證失敗
            if (!ModelState.IsValid)
            {
                var departments = await _context.Departments
                    .Where(d => d.IsActive)
                    .ToListAsync();

                ViewBag.Departments = departments;

                return View();
            }


            // 4. 找到「一般員工」
            var accountLevel = await _context.AccountLevels
                .FirstOrDefaultAsync(a =>
                    a.LevelName == "一般員工" &&
                    a.IsActive);

            if (accountLevel == null)
            {
                ModelState.AddModelError(
                    "",
                    "系統找不到「一般員工」帳號等級。");

                var departments = await _context.Departments
                    .Where(d => d.IsActive)
                    .ToListAsync();

                ViewBag.Departments = departments;

                return View();
            }


            // 5. 建立 Employee
            var employee = new Employee
            {
                EmployeeNo = employeeNo,
                EmployeeName = employeeName,
                DepartmentId = departmentId,
                AccountLevelId = accountLevel.AccountLevelId,
                IsActive = true
            };


            // 6. 密碼 Hash
            employee.PasswordHash =
                _passwordHasher.HashPassword(
                    employee,
                    password);


            // 7. 儲存
            _context.Employees.Add(employee);

            await _context.SaveChangesAsync();


            // 8. 註冊成功
            return RedirectToAction(
                nameof(RegisterSuccess));
        }


        // 註冊成功畫面
        public IActionResult RegisterSuccess()
        {
            return View();
        }


        // =========================
        // Login
        // =========================

        // GET: Account/Login
        public IActionResult Login(string returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction(
                    "List",
                    "Course");
            }

            ViewData["ReturnUrl"] = returnUrl;

            return View();
        }


        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
    string employeeNo,
    string password,
    string returnUrl = null)
        {
            // 1. 找員工
            var employee = await _context.Employees
                .Include(e => e.AccountLevel)
                .FirstOrDefaultAsync(e =>
                    e.EmployeeNo == employeeNo);


            // 2. 找不到員工
            if (employee == null)
            {
                ModelState.AddModelError(
                    "",
                    "員工編號或密碼錯誤。");
                ViewData["ReturnUrl"] = returnUrl;
                return View();
            }


            // 3. 帳號是否啟用
            if (!employee.IsActive)
            {
                ModelState.AddModelError(
                    "",
                    "此帳號目前已停用。");

                return View();
            }


            // 4. 驗證密碼
            var result =
                _passwordHasher.VerifyHashedPassword(
                    employee,
                    employee.PasswordHash,
                    password);


            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    "",
                    "員工編號或密碼錯誤。");

                return View();
            }


            // 5. 建立 Claims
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
                    employee.AccountLevel.LevelName)
            };


            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);


            var principal = new ClaimsPrincipal(identity);


            // 6. 建立登入 Cookie
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    //設定心跳
                    IsPersistent = true//跟電腦設定一樣30分
                    //ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),//有效時間8小時
                    //AllowRefresh = true//有使用會刷新
                });


            // 7. 登入成功
            if (!string.IsNullOrEmpty(returnUrl) &&
     Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(
                "List",
                "Course");
        }

        //忘記密碼
        // =========================
        // Forgot Password
        // =========================

        // GET: Account/ForgotPassword
        public IActionResult ForgotPassword()
        {
            return View();
        }


        // POST: Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            string employeeNo)
        {
            // 1. 找員工
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeNo == employeeNo);


            // 2. 找不到員工
            if (employee == null)
            {
                ModelState.AddModelError(
                    "EmployeeNo",
                    "找不到此員工編號。");

                return View();
            }


            // 3. 帳號是否啟用
            if (!employee.IsActive)
            {
                ModelState.AddModelError(
                    "EmployeeNo",
                    "此帳號目前已停用。");

                return View();
            }


            // 4. 前往重設密碼
            return RedirectToAction(
                nameof(ResetPassword),
                new { employeeNo = employee.EmployeeNo });
        }


        // GET: Account/ResetPassword
        public async Task<IActionResult> ResetPassword(
            string employeeNo)
        {
            if (string.IsNullOrWhiteSpace(employeeNo))
            {
                return RedirectToAction(
                    nameof(ForgotPassword));
            }


            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeNo == employeeNo);


            if (employee == null)
            {
                return RedirectToAction(
                    nameof(ForgotPassword));
            }


            return View(employee);
        }


        // POST: Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string employeeNo,
            string password,
            string confirmPassword)
        {
            // 1. 找員工
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeNo == employeeNo);


            if (employee == null)
            {
                return RedirectToAction(
                    nameof(ForgotPassword));
            }


            // 2. 檢查密碼
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    "Password",
                    "請輸入新密碼。");
            }


            if (password != confirmPassword)
            {
                ModelState.AddModelError(
                    "ConfirmPassword",
                    "兩次輸入的密碼不一致。");
            }


            // 驗證失敗
            if (!ModelState.IsValid)
            {
                return View(employee);
            }


            // 3. 重新 Hash 密碼
            employee.PasswordHash =
                _passwordHasher.HashPassword(
                    employee,
                    password);


            // 4. 儲存
            await _context.SaveChangesAsync();


            // 5. 修改成功
            return RedirectToAction(
                nameof(Login));
        }

        //

        // =========================
        // Logout
        // =========================

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction(
                "Index",
                "Home");
        }
    }
}