using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;
using TrainingSystem.Services;

namespace TrainingSystem.Controllers
{
    [Authorize]
    public class TrainingHoursController : Controller
    {
        private readonly TrainingSystemContext _context;
        private readonly SearchService _searchService;
        private readonly PaginationService _paginationService;

        public TrainingHoursController(TrainingSystemContext context, SearchService searchService,
            PaginationService paginationService)
        {
            _context = context;
            _searchService = searchService;
            _paginationService = paginationService;
        }

        // =========================
        // 一般員工：累積的時數
        // =========================

        public async Task<IActionResult> MyHours()
        {
            var employeeIdString =
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                ?.Value;

            if (string.IsNullOrEmpty(employeeIdString))
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdString);

            int year = DateTime.Now.Year;

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == employeeId);

            if (employee == null)
            {
                return NotFound();
            }

            var records = await _context.TrainingRecords
                .Include(r => r.Course)
                .Where(r =>
                    r.EmployeeId == employeeId &&
                    r.CheckInTime.Year == year)
                .OrderByDescending(r => r.CheckInTime)
                .ToListAsync();

            ViewBag.Employee = employee;
            ViewBag.Year = year;

            ViewBag.TotalHours = records
                .Sum(r => r.RecognizedHours);

            return View(records);
        }


        // =========================
        // 管理者：所有員工時數
        // =========================

        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> AllHours(string? searchString, int? year,
       int page = 1)
        {
            const int pageSize = 10;
            int selectedYear = year ?? DateTime.Now.Year;

            var query = _context.Employees
                .Select(e => new EmployeeTrainingHoursDto
                {
                    EmployeeId = e.EmployeeId,
                    EmployeeNo = e.EmployeeNo,
                    EmployeeName = e.EmployeeName,
                    DepartmentName = e.Department.DepartmentName,
                    Year = selectedYear,

                    TotalHours = _context.TrainingRecords
                .Where(r =>
                      r.EmployeeId == e.EmployeeId &&
                       r.CheckInTime.Year == selectedYear)
                       .Sum(r => r.RecognizedHours)
                });

            query = _searchService.SearchTrainingHours(
                query,
                searchString);

            query = query.OrderBy(e => e.EmployeeNo);

            var result = await _paginationService.PaginateAsync(
                query,
                page,
                pageSize);

            ViewData["SearchString"] = searchString;
            ViewBag.SelectedYear = selectedYear;

            return View(result);
        }
        // 管理者：查看員工上過哪些課
        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> EmployeeRecords(
            int id,
            int? year)
        {
            int selectedYear = year ?? DateTime.Now.Year;

            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
            {
                return NotFound();
            }

            var records = await _context.TrainingRecords
                .Include(r => r.Course)
                .Where(r =>
                    r.EmployeeId == id &&
                    r.CheckInTime.Year == selectedYear)
                .OrderByDescending(r => r.Course.CourseDate)
                .ThenBy(r => r.Course.StartTime)
                .Select(r => new EmployeeTrainingRecordDto
                {
                    CourseId = r.CourseId,
                    CourseName = r.Course.CourseName,
                    CourseDate = r.Course.CourseDate,
                    StartTime = r.Course.StartTime,
                    EndTime = r.Course.EndTime,
                    Location = r.Course.Location,
                    RecognizedHours = r.RecognizedHours,
                    CheckInTime = r.CheckInTime
                })
                .ToListAsync();

            ViewBag.Employee = employee;
            ViewBag.SelectedYear = selectedYear;

            return View(records);
        }

        // =========================
        // 管理者：匯出 CSV
        // =========================

        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> Export(int? year)
        {
            int selectedYear = year ?? DateTime.Now.Year;

            var employees = await _context.Employees
                .Include(e => e.Department)
                .OrderBy(e => e.EmployeeNo)
                .ToListAsync();

            var records = await _context.TrainingRecords
                .Where(r => r.CheckInTime.Year == selectedYear)
                .ToListAsync();

            var csv = new System.Text.StringBuilder();

            csv.Append('\uFEFF');

            csv.AppendLine(
                $"員工編號,員工姓名,部門,{selectedYear}年教育訓練總時數");

            foreach (var employee in employees)
            {
                var totalHours = records
                    .Where(r => r.EmployeeId == employee.EmployeeId)
                    .Sum(r => r.RecognizedHours);

                csv.AppendLine(
                    $"{employee.EmployeeNo}," +
                    $"{employee.EmployeeName}," +
                    $"{employee.Department.DepartmentName}," +
                    $"{totalHours:0.##}");
            }

            var bytes =
                System.Text.Encoding.UTF8.GetBytes(csv.ToString());

            return File(
                bytes,
                "text/csv",
                $"教育訓練時數_{selectedYear}.csv");
        }
    }
}