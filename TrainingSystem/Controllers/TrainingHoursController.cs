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


        public async Task<IActionResult> MyHours(int? year, int? quarter)
        {
            // 1. 取得目前登入員工 ID
            var employeeIdString =
                User.FindFirst(
                    System.Security.Claims.ClaimTypes.NameIdentifier)
                ?.Value;

            if (string.IsNullOrEmpty(employeeIdString))
            {
                return Unauthorized();
            }

            int employeeId = int.Parse(employeeIdString);

            // 2. 設定預設年度與季度
            int selectedYear = year ?? DateTime.Now.Year;
            int selectedQuarter = quarter ?? GetCurrentQuarter();

            // 3. 計算季度日期範圍
            var (startDate, endDate) =
                GetQuarterDateRange(selectedYear, selectedQuarter);

            // 4. 查詢員工資料
            var employee = await _context.Employees
                .FirstOrDefaultAsync(e =>
                 e.EmployeeId == employeeId &&
                 e.IsActive);

            if (employee == null)
            {
                return NotFound();
            }

            // 5. 查詢指定年度、季度的訓練紀錄
            var records = await _context.TrainingRecords
                .Include(r => r.Course)
                .Where(r =>
                    r.EmployeeId == employeeId &&
                    r.Course.CourseDate >= startDate &&
                    r.Course.CourseDate < endDate)
                .OrderByDescending(r => r.CheckInTime)
                .ToListAsync();


            // 6. 傳遞資料給 View
            ViewBag.Employee = employee;
            ViewBag.Year = selectedYear;
            ViewBag.Quarter = selectedQuarter;

            // 7. 計算目前季度的總認列時數
            ViewBag.TotalHours = records
                .Sum(r => r.RecognizedHours);
            // 8. 取得本次紀錄中屬於選修的課程 ID
            var courseIds = records
                .Select(r => r.CourseId)
                .Distinct()
                .ToList();

            var electiveCourseIds = await _context.TrainingCourseDepartments
                .Where(d => courseIds.Contains(d.CourseId))
                .Select(d => d.CourseId)
                .Distinct()
                .ToListAsync();

            // 9. 分別計算必修與選修時數
            ViewBag.ElectiveHours = records
                .Where(r => electiveCourseIds.Contains(r.CourseId))
                .Sum(r => r.RecognizedHours);

            ViewBag.RequiredHours = records
                .Where(r => !electiveCourseIds.Contains(r.CourseId))
                .Sum(r => r.RecognizedHours);
            // 傳遞選修課程 ID 給 View，供課程明細判斷類型
            ViewBag.ElectiveCourseIds = electiveCourseIds;

            return View(records);
        }



        // =========================
        // 管理者：所有員工時數
        // =========================


        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> AllHours(
            string? searchString,
            int? year,
            int? quarter,
            int page = 1)
        {
            const int pageSize = 10;

            // 1. 設定年度與季度
            int selectedYear = year ?? DateTime.Now.Year;
            int selectedQuarter = quarter ?? GetCurrentQuarter();

            // 2. 計算季度日期範圍
            var (startDate, endDate) =
                GetQuarterDateRange(selectedYear, selectedQuarter);

            // 3. 查詢所有員工的季度訓練時數
            var query = _context.Employees
                .Where(e => e.IsActive)
                .Select(e => new EmployeeTrainingHoursDto
     {
                    EmployeeId = e.EmployeeId,
                    EmployeeNo = e.EmployeeNo,
                    EmployeeName = e.EmployeeName,
                    DepartmentName = e.Department == null
                    ? "未設定部門"
                    : e.Department.DepartmentName,
                    Year = selectedYear,

                    // 必修時數：沒有指定開放部門的課程
                    RequiredHours = _context.TrainingRecords
    .Where(r =>
        r.EmployeeId == e.EmployeeId &&
        r.Course.CourseDate >= startDate &&
        r.Course.CourseDate < endDate &&
        !_context.TrainingCourseDepartments
            .Any(d => d.CourseId == r.CourseId))
    .Sum(r => r.RecognizedHours),

                    // 選修時數：有指定開放部門的課程
                    ElectiveHours = _context.TrainingRecords
    .Where(r =>
        r.EmployeeId == e.EmployeeId &&
        r.Course.CourseDate >= startDate &&
        r.Course.CourseDate < endDate &&
        _context.TrainingCourseDepartments
            .Any(d => d.CourseId == r.CourseId))
    .Sum(r => r.RecognizedHours),

                    // 總認列時數
                    TotalHours = _context.TrainingRecords
    .Where(r =>
        r.EmployeeId == e.EmployeeId &&
        r.Course.CourseDate >= startDate &&
        r.Course.CourseDate < endDate)
    .Sum(r => r.RecognizedHours)
                });

            // 4. 保留原本員工搜尋功能
            query = _searchService.SearchTrainingHours(
                query,
                searchString);
            //依部門做排序
            query = query
           .OrderBy(e => e.DepartmentName)
           .ThenBy(e => e.EmployeeNo);

            // 5. 分頁
            var result = await _paginationService.PaginateAsync(
                query,
                page,
                pageSize);

            // 6. 傳遞篩選條件給 View
            ViewData["SearchString"] = searchString;
            ViewBag.SelectedYear = selectedYear;
            ViewBag.SelectedQuarter = selectedQuarter;

            return View(result);
        }

        // 管理者：查看員工上過哪些課

        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> EmployeeRecords(
            int id,
            int? year,
            int? quarter)
        {
            // 1. 設定年度與季度
            int selectedYear = year ?? DateTime.Now.Year;
            int selectedQuarter = quarter ?? GetCurrentQuarter();

            // 2. 計算季度日期範圍
            var (startDate, endDate) =
                GetQuarterDateRange(selectedYear, selectedQuarter);

            // 3. 查詢員工資料
            var employee = await _context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
            {
                return NotFound();
            }

            // 4. 查詢該員工指定季度的訓練紀錄
            var records = await _context.TrainingRecords
                .Include(r => r.Course)
                .Where(r =>
                    r.EmployeeId == id &&
                    r.Course.CourseDate >= startDate &&
                    r.Course.CourseDate < endDate)
                .OrderByDescending(r => r.Course.CourseDate)
                .ThenBy(r => r.Course.StartTime)
               .Select(r => new EmployeeTrainingRecordDto
               {
                   CourseId = r.CourseId,

                   // 有部門關聯 = 選修，沒有 = 必修
                   IsElective = _context.TrainingCourseDepartments
                  .Any(d => d.CourseId == r.CourseId),

                   CourseName = r.Course.CourseName,
                   CourseDate = r.Course.CourseDate,
                   StartTime = r.Course.StartTime,
                   EndTime = r.Course.EndTime,
                   Location = r.Course.Location,
                   RecognizedHours = r.RecognizedHours,
                   CheckInTime = r.CheckInTime
               })
                .ToListAsync();

            // 5. 傳遞資料給 View
            ViewBag.Employee = employee;
            ViewBag.SelectedYear = selectedYear;
            ViewBag.SelectedQuarter = selectedQuarter;

            return View(records);
        }


        //加入季度功能
        // 取得目前季度
        private static int GetCurrentQuarter()
        {
            return ((DateTime.Now.Month - 1) / 3) + 1;
        }

        // 取得指定年度與季度的日期範圍
        private static (DateOnly StartDate, DateOnly EndDate) GetQuarterDateRange(
            int year,
            int quarter)
        {
            // 全年
            if (quarter == 0)
            {
                return (
                    new DateOnly(year, 1, 1),
                    new DateOnly(year + 1, 1, 1)
                );
            }
            // 季度
            if (quarter < 1 || quarter > 4)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quarter),
                    "季度必須介於 1 到 4。");
            }

            int startMonth = (quarter - 1) * 3 + 1;

            DateOnly startDate = new DateOnly(year, startMonth, 1);
            DateOnly endDate = startDate.AddMonths(3);

            return (startDate, endDate);
        }


        // =========================
        // 管理者：匯出 CSV
        // =========================


        [Authorize(Roles = "教育訓練管理者,系統管理者")]
        public async Task<IActionResult> Export(int? year, int? quarter)
        {
            // 1. 設定年度與季度
            int selectedYear = year ?? DateTime.Now.Year;
            int selectedQuarter = quarter ?? GetCurrentQuarter();

            // 2. 計算季度日期範圍
            var (startDate, endDate) =
                GetQuarterDateRange(selectedYear, selectedQuarter);

            // 3. 查詢所有員工
            var employees = await _context.Employees
                  .Where(e => e.IsActive && e.EmployeeNo != "ADMIN001")
                .Include(e => e.Department)
                .OrderBy(e => e.EmployeeNo)
                .ToListAsync();

            // 4. 查詢指定季度的訓練紀錄
            var records = await _context.TrainingRecords
                .Where(r =>
                    r.Course.CourseDate >= startDate &&
                    r.Course.CourseDate < endDate)
                .ToListAsync();
            // 取得本次紀錄中的課程 ID
            var courseIds = records
                .Select(r => r.CourseId)
                .Distinct()
                .ToList();

            // 找出選修課程 ID
            var electiveCourseIds = await _context.TrainingCourseDepartments
                .Where(d => courseIds.Contains(d.CourseId))
                .Select(d => d.CourseId)
                .Distinct()
                .ToListAsync();

            // 5. 建立 CSV
            var csv = new System.Text.StringBuilder();

            csv.Append('\uFEFF');

            string periodName = selectedQuarter == 0
                 ? "全年"
                 : $"第{selectedQuarter}季";

            csv.AppendLine(
      $"員工編號,員工姓名,部門,{selectedYear}年{periodName}必修時數,{selectedYear}年{periodName}選修時數,{selectedYear}年{periodName}總認列時數");

            // 6. 計算每位員工的季度總時數
            foreach (var employee in employees)
            {
                // 取得該員工的訓練紀錄
                var employeeRecords = records
                    .Where(r => r.EmployeeId == employee.EmployeeId)
                    .ToList();

                // 必修時數
                var requiredHours = employeeRecords
                    .Where(r => !electiveCourseIds.Contains(r.CourseId))
                    .Sum(r => r.RecognizedHours);

                // 選修時數
                var electiveHours = employeeRecords
                    .Where(r => electiveCourseIds.Contains(r.CourseId))
                    .Sum(r => r.RecognizedHours);

                // 總認列時數
                var totalHours = employeeRecords
                    .Sum(r => r.RecognizedHours);

                csv.AppendLine(
                     $"{employee.EmployeeNo}," +
                     $"{employee.EmployeeName}," +
                     $"{employee.Department?.DepartmentName ?? "未設定部門"}," +
                     $"{requiredHours:0.##}," +
                     $"{electiveHours:0.##}," +
                     $"{totalHours:0.##}");
            }

            // 7. 產生 CSV 檔案
            var bytes =
                System.Text.Encoding.UTF8.GetBytes(csv.ToString());

            return File(
                bytes,
                "text/csv",
               $"教育訓練時數_{selectedYear}_{(selectedQuarter == 0 ? "全年" : $"Q{selectedQuarter}")}.csv");
        }

    }
}