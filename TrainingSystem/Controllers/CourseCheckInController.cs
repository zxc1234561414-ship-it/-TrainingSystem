using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;

namespace TrainingSystem.Controllers
{
    [Authorize]//沒有設定權限
    public class CourseCheckInController : Controller
    {//手機簽到畫面
        private readonly TrainingSystemContext _context;

        public CourseCheckInController(TrainingSystemContext context)
        {
            _context = context;
        }

        // GET: CourseCheckIn/CheckIn?courseId=2
        [HttpGet]
        public async Task<IActionResult> CheckIn(int? courseId)
        {
            if (courseId == null)
            {
                return NotFound();
            }

            // 取得目前登入員工
            var employeeIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            // 找課程
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == courseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
            }

            // 確認員工是否有報名
            var registration =
                await _context.TrainingRegistrations
                    .FirstOrDefaultAsync(r =>
                        r.EmployeeId == employeeId &&
                        r.CourseId == courseId &&
                        r.Status == "已報名");

            if (registration == null)
            {
                return View("CheckInError");
            }

            // 確認是否已簽到
            var alreadyCheckedIn =
                await _context.TrainingRecords
                    .AnyAsync(r =>
                        r.EmployeeId == employeeId &&
                        r.CourseId == courseId);

            if (alreadyCheckedIn)
            {
                return View("AlreadyCheckedIn");
            }

            return View(course);
        }

        // POST: CourseCheckIn/CheckIn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int courseId)
        {
            var employeeIdClaim =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (employeeIdClaim == null)
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdClaim);

            // 找課程
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c =>
                    c.CourseId == courseId &&
                    c.IsActive);

            if (course == null)
            {
                return NotFound();
            }

            // 確認是否有報名
            var registration =
                await _context.TrainingRegistrations
                    .FirstOrDefaultAsync(r =>
                        r.EmployeeId == employeeId &&
                        r.CourseId == courseId &&
                        r.Status == "已報名");

            if (registration == null)
            {
                return View("CheckInError");
            }

            // 防止重複簽到
            var alreadyCheckedIn =
                await _context.TrainingRecords
                    .AnyAsync(r =>
                        r.EmployeeId == employeeId &&
                        r.CourseId == courseId);

            if (alreadyCheckedIn)
            {
                return View("AlreadyCheckedIn");
            }

            // 計算課程時數
            decimal recognizedHours =
                (decimal)(course.EndTime - course.StartTime).TotalHours;

            // 建立簽到紀錄
            var trainingRecord = new TrainingRecord
            {
                EmployeeId = employeeId,
                CourseId = courseId,
                CheckInTime = DateTime.Now,
                AttendanceStatus = "出席",
                RecognizedHours = recognizedHours
            };

            _context.TrainingRecords.Add(trainingRecord);

            await _context.SaveChangesAsync();

            return View("CheckInSuccess", trainingRecord);
        }
    }
}