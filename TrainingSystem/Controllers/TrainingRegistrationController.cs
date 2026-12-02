using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;
using TrainingSystem.Services.SSO;

namespace TrainingSystem.Controllers
{
    [Authorize]
    public class TrainingRegistrationController : Controller
    {
        private readonly TrainingSystemContext _context;
        private readonly SsoDepartmentService _departmentService;

        public TrainingRegistrationController(
     TrainingSystemContext context,
     SsoDepartmentService departmentService)
        {
            _context = context;
            _departmentService = departmentService;
        }

        // GET: TrainingRegistration/Create?courseId=5       報名畫面
        public async Task<IActionResult> Create(int courseId)
        {
            var employeeIdClaim = User.FindFirstValue(
    ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);
            // 取得員工的 SSO 部門 ID
            int? ssoDepartmentId =
                await GetEmployeeSsoDepartmentIdAsync(employeeId);
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == courseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
            }
            // 檢查員工是否有權限報名
            var hasPermission =
                await HasCourseDepartmentPermissionAsync(
                    courseId,
                    ssoDepartmentId);

            if (!hasPermission)
            {
                return Forbid();
            }

            var dto = new TrainingRegistrationCreateDto
            {
                CourseId = course.CourseId
            };

            ViewBag.Course = course;

            return View(dto);
        }

        [HttpPost]//儲存
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
    TrainingRegistrationCreateDto dto)
        {
            // 取得目前登入者的 EmployeeId
            var employeeIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            // 取得員工的 SSO 部門 ID
            int? ssoDepartmentId =
                await GetEmployeeSsoDepartmentIdAsync(employeeId);

            // 確認課程存在
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == dto.CourseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
            }
            // 檢查員工是否有權限報名
            var hasPermission =
                await HasCourseDepartmentPermissionAsync(
                    dto.CourseId,
                    ssoDepartmentId);

            if (!hasPermission)
            {
                return Forbid();
            }

            // 確認是否已經報名
            var alreadyRegistered = await _context.TrainingRegistrations
                .AnyAsync(r =>
                    r.EmployeeId == employeeId &&
                    r.CourseId == dto.CourseId);

            if (alreadyRegistered)
            {
                ModelState.AddModelError(
                    "",
                    "你已經報名這門課程。");

                ViewBag.Course = course;

                return View(dto);
            }
            // 確認課程是否有人數限制
            if (course.Capacity.HasValue)
            {
                // 計算目前有效報名人數
                int registeredCount = await _context.TrainingRegistrations
                    .CountAsync(r =>
                        r.CourseId == dto.CourseId &&
                        r.Status == "已報名");

                // 確認是否額滿
                if (registeredCount >= course.Capacity.Value)
                {
                    ModelState.AddModelError(
                        "",
                        "此課程報名人數已額滿。");

                    ViewBag.Course = course;

                    return View(dto);
                }
            }

            // 建立報名資料
            var registration = new TrainingRegistration
            {
                EmployeeId = employeeId,
                CourseId = dto.CourseId
            };

            _context.TrainingRegistrations.Add(registration);

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(MyRegistrations));
        }

        //寫入資料
        [Authorize]
        public async Task<IActionResult> MyRegistrations()
        {
            var employeeIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            int year = DateTime.Now.Year;

            var registrations = await _context.TrainingRegistrations
                .Include(r => r.Course)
                .Where(r =>
                    r.EmployeeId == employeeId &&
                    r.Course.CourseDate.Year == year)
                .OrderByDescending(r => r.Course.CourseDate)
                .ThenBy(r => r.Course.StartTime)
                .ToListAsync();

            var checkedInCourseIds = await _context.TrainingRecords
                .Where(r =>
                    r.EmployeeId == employeeId &&
                    r.CheckInTime.Year == year)
                .Select(r => r.CourseId)
                .ToListAsync();

            ViewBag.CheckedInCourseIds = checkedInCourseIds;
            ViewBag.Year = year;

            return View(registrations);
        }
        //取消報名
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var employeeIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            var registration = await _context.TrainingRegistrations
      .Include(r => r.Course)
      .FirstOrDefaultAsync(r =>
          r.RegistrationId == id &&
          r.EmployeeId == employeeId);

            if (registration == null)
            {
                return NotFound();
            }

            if (!registration.Course.IsActive)
            {
                TempData["ErrorMessage"] =
                    "課程已結束，無法取消報名。";

                return RedirectToAction(nameof(MyRegistrations));
            }

            if (registration == null)
            {
                return NotFound();
            }

            _context.TrainingRegistrations.Remove(registration);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(MyRegistrations));
        }
        // 共用方法：取得員工對應的 SSO 部門 ID
        private async Task<int?> GetEmployeeSsoDepartmentIdAsync(
            int employeeId)
        {
            // 取得員工的部門名稱
            var employeeDepartmentName = await _context.Employees
                .Where(e => e.EmployeeId == employeeId)
                .Select(e => e.Department != null
                    ? e.Department.DepartmentName
                    : null)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(employeeDepartmentName))
            {
                return null;
            }

            // 依照部門名稱取得 SSO 部門 ID
            var ssoDepartment =
                (await _departmentService.GetAllDepartmentsAsync())
                .FirstOrDefault(d =>
                    d.Name.Trim() == employeeDepartmentName.Trim());

            return ssoDepartment?.Id;
        }

        // 共用方法：檢查員工是否有權限報名課程
        private async Task<bool> HasCourseDepartmentPermissionAsync(
            int courseId,
            int? ssoDepartmentId)
        {
            // 沒有指定開放部門，代表全公司都能報名
            var hasDepartmentRestriction =
                await _context.TrainingCourseDepartments
                    .AnyAsync(d => d.CourseId == courseId);

            if (!hasDepartmentRestriction)
            {
                return true;
            }

            // 有指定部門，檢查員工的 SSO 部門 ID
            if (!ssoDepartmentId.HasValue)
            {
                return false;
            }

            return await _context.TrainingCourseDepartments
                .AnyAsync(d =>
                    d.CourseId == courseId &&
                    d.SsoDepartmentId == ssoDepartmentId.Value);
        }
    }

}