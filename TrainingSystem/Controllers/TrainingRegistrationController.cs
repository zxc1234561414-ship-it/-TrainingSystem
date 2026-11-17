using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;

namespace TrainingSystem.Controllers
{
    [Authorize]
    public class TrainingRegistrationController : Controller
    {
        private readonly TrainingSystemContext _context;

        public TrainingRegistrationController(
            TrainingSystemContext context)
        {
            _context = context;
        }

        // GET: TrainingRegistration/Create?courseId=5       報名畫面
        public async Task<IActionResult> Create(int courseId)
        {
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == courseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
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

            // 確認課程存在
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == dto.CourseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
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
    }
}