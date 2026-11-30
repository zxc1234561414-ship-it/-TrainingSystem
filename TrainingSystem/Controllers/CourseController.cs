using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;
using System.Security.Claims;//目前登入者
using QRCoder;//QR碼套件要先安裝



namespace TrainingSystem.Controllers
{
    [Authorize]
    public class CourseController : Controller
    {//課程列表
        private readonly TrainingSystemContext _context;

        public CourseController(TrainingSystemContext context)
        {
            _context = context;
        }

        // 一般員工查看課程列表
        public async Task<IActionResult> List()
        {
            // ========================================
            // 檢查 SSO Token 是否有保存到登入 Cookie
            // ========================================

            var accessToken =
                await HttpContext.GetTokenAsync("access_token");

            var refreshToken =
                await HttpContext.GetTokenAsync("refresh_token");

            var expiresAt =
                await HttpContext.GetTokenAsync("expires_at");

            // 只檢查是否存在，不顯示 Token 內容
            var hasAccessToken =
                !string.IsNullOrWhiteSpace(accessToken);

            var hasRefreshToken =
                !string.IsNullOrWhiteSpace(refreshToken);

            var hasExpiresAt =
                !string.IsNullOrWhiteSpace(expiresAt);
            // 取得目前登入者的 EmployeeId
            var employeeIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            var courses = await _context.TrainingCourses
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.CourseDate)//排序新的在前
                .ThenByDescending(c => c.StartTime)//跟著前面的設定
                .Select(c => new TrainingCourseListDto
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseName,
                    Description = c.Description,
                    CourseDate = c.CourseDate,
                    StartTime = c.StartTime,
                    EndTime = c.EndTime,
                    Location = c.Location,

                    // 判斷目前登入者是否已報名
            IsRegistered = c.TrainingRegistrations
                .Any(r => r.EmployeeId == employeeId),

                })
                .ToListAsync();

            return View(courses);
        }
        // 一般員工查看課程列表詳細
        public async Task<IActionResult> Details(int? id)
        {
            var employeeIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.TrainingCourses
                .Where(c => c.CourseId == id && c.IsActive)
                .Select(c => new TrainingCourseDetailsDto
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseName,
                    Description = c.Description,
                    CourseDate = c.CourseDate,
                    StartTime = c.StartTime,
                    EndTime = c.EndTime,
                    Location = c.Location,
                    MapEmbedUrl = c.MapEmbedUrl,
                    CourseHours = (decimal)(c.EndTime - c.StartTime).TotalHours,
                    IsRegistered = c.TrainingRegistrations
                   .Any(r => r.EmployeeId == employeeId)
                })
                .FirstOrDefaultAsync();

            if (course == null)
            {
                return NotFound();
            }

            return View(course);
        }

    }
}