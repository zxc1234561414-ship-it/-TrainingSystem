using Microsoft.AspNetCore.Authorization;//要有這個權限控制
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
//目前這裡給管理者做使用
using System.Security.Claims;//目前登入者
using System.Text.RegularExpressions;//解析 iframe 的 src 網址
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;//接收地圖 DTO
using TrainingSystem.Services;//使用關鍵字搜尋
using TrainingSystem.Services.SSO;
using TrainingSystem.ViewModels;

namespace TrainingSystem.Controllers
{
    [Authorize(Roles = "教育訓練管理者,系統管理者")]//加入權限控制
    public class TrainingCoursesController : Controller
    {   //管理課程
        private readonly TrainingSystemContext _context;
        private readonly SearchService _searchService;
        private readonly PaginationService _paginationService;
        private readonly SsoDepartmentService _departmentService;
        //建構值
        public TrainingCoursesController(
     TrainingSystemContext context,
     SearchService searchService,
     PaginationService paginationService,
    SsoDepartmentService departmentService)
        {
            _context = context;
            _searchService = searchService;
            _paginationService = paginationService;
            _departmentService = departmentService;
        }
        // 計算課程時數
        private decimal CalculateCourseHours(TimeOnly startTime, TimeOnly endTime)
        {
            TimeSpan duration = endTime - startTime;

            return (decimal)duration.TotalHours;
        }
        // 確認課程是否已經實際結束
        private bool HasCourseEnded(TrainingCourse course)
        {
            var endDateTime = course.CourseDate
                .ToDateTime(course.EndTime);

            return DateTime.Now >= endDateTime;
        }
        // 確認課程是否存在
        private bool TrainingCourseExists(int id)
        {
            return _context.TrainingCourses
                .Any(e => e.CourseId == id);
        }

        //查詢目前有的資料
        // GET: TrainingCourses
        public async Task<IActionResult> Index(
     string? searchString,
     int page = 1)
        {
            const int pageSize = 10;

            var courses = _context.TrainingCourses
                .AsQueryable();

            // 使用共用搜尋
            courses = _searchService.SearchCourses(
                courses,
                searchString);

            // 使用共用分頁
            var result = await _paginationService.PaginateAsync(
                courses
                    .OrderByDescending(c => c.CourseDate)
                    .ThenByDescending(c => c.StartTime),
                page,
                pageSize);

            ViewData["SearchString"] = searchString;

            return View(result);
        }
        // GET: TrainingCourses/Create=================新增畫面
        public async Task<IActionResult> Create()
        {
            var viewModel = new TrainingCourseCreateViewModel
            {
                Departments = await _departmentService.GetAllDepartmentsAsync(),
                TrainingCourse = new TrainingCourse
                {
                    CourseDate = DateOnly.FromDateTime(DateTime.Today)
                }
            };

            return View(viewModel);
        }
        // POST: TrainingCourses/Create===============儲存
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            TrainingCourseCreateViewModel viewModel,
            TrainingCourseMapDto mapDto)
        {
            // 重新取得部門清單，避免驗證失敗時畫面沒有部門資料
            viewModel.Departments = await _departmentService
                .GetAllDepartmentsAsync();

            var trainingCourse = viewModel.TrainingCourse;

            // 驗證選擇的 SSO 部門是否存在
            var validDepartmentIds = viewModel.Departments
                .Select(d => d.Id)
                .ToHashSet();

            if (viewModel.SelectedDepartmentIds.Any(
                id => !validDepartmentIds.Contains(id)))
            {
                ModelState.AddModelError(
                    "SelectedDepartmentIds",
                    "選擇的部門資料無效，請重新選擇。");
            }

            if (ModelState.IsValid)
            {
                // 不允許建立今天以前的課程
                if (trainingCourse.CourseDate < DateOnly.FromDateTime(DateTime.Today))
                {
                    ModelState.AddModelError(
                        "TrainingCourse.CourseDate",
                        "課程日期不可早於今天。");

                    return View(viewModel);
                }

                if (trainingCourse.EndTime <= trainingCourse.StartTime)
                {
                    ModelState.AddModelError(
                        "TrainingCourse.EndTime",
                        "結束時間必須晚於開始時間。");

                    return View(viewModel);
                }

                // 驗證 Google Maps iframe 嵌入網址
                if (!string.IsNullOrWhiteSpace(mapDto.MapEmbedCode))
                {
                    var match = Regex.Match(
                        mapDto.MapEmbedCode,
                        "src\\s*=\\s*['\"](?<url>[^'\"]+)['\"]",
                        RegexOptions.IgnoreCase);

                    if (!match.Success ||
                        !Uri.TryCreate(
                            match.Groups["url"].Value,
                            UriKind.Absolute,
                            out var mapUri) ||
                        mapUri.Scheme != Uri.UriSchemeHttps ||
                        mapUri.Host != "www.google.com" ||
                        mapUri.AbsolutePath != "/maps/embed")
                    {
                        ModelState.AddModelError(
                            "mapDto.MapEmbedCode",
                            "請提供有效的 Google Maps 嵌入程式碼。");

                        return View(viewModel);
                    }

                    trainingCourse.MapEmbedUrl = mapUri.AbsoluteUri;
                }

                // 計算課程時數
                decimal hours = CalculateCourseHours(
                    trainingCourse.StartTime,
                    trainingCourse.EndTime
                );

                // 開始資料庫交易
                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                try
                {
                    // 1. 儲存課程
                    _context.Add(trainingCourse);

                    await _context.SaveChangesAsync();

                    // 2. 儲存選擇的開放部門
                    if (viewModel.SelectedDepartmentIds.Any())
                    {
                        var selectedDepartments = viewModel.SelectedDepartmentIds
                            .Distinct()
                            .Select(departmentId => new TrainingCourseDepartment
                            {
                                CourseId = trainingCourse.CourseId,
                                SsoDepartmentId = departmentId
                            })
                            .ToList();

                        _context.TrainingCourseDepartments.AddRange(
                            selectedDepartments);

                        await _context.SaveChangesAsync();
                    }

                    // 3. 全部成功，提交交易
                    await transaction.CommitAsync();

                    return RedirectToAction(nameof(Index));
                }
                catch
                {
                    // 4. 發生錯誤，取消交易
                    await transaction.RollbackAsync();

                    throw;
                }
            }

            return View(viewModel);
        }




        // GET: TrainingCourses/Details/5=====================詳細資料
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var trainingCourse = await _context.TrainingCourses
                .FirstOrDefaultAsync(m => m.CourseId == id);

            if (trainingCourse == null)
            {
                return NotFound();
            }

            return View(trainingCourse);
        }
        // GET: TrainingCourses/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var trainingCourse =
                await _context.TrainingCourses.FindAsync(id);

            if (trainingCourse == null)
            {
                return NotFound();
            }

            // 課程實際結束後，不允許修改
            if (HasCourseEnded(trainingCourse))
            {
                return BadRequest("課程已結束，無法修改。");
            }

            var viewModel = new TrainingCourseCreateViewModel
            {
                TrainingCourse = trainingCourse,

                Departments = await _departmentService
         .GetAllDepartmentsAsync(),

                SelectedDepartmentIds = await _context.TrainingCourseDepartments
         .Where(d => d.CourseId == trainingCourse.CourseId)
         .Select(d => d.SsoDepartmentId)
         .ToListAsync()
            };

            return View(viewModel);
        }
        // POST: TrainingCourses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            TrainingCourseCreateViewModel viewModel,
            TrainingCourseMapDto mapDto)
        {
            var trainingCourse = viewModel.TrainingCourse;
            viewModel.Departments = await _departmentService
    .GetAllDepartmentsAsync();
            var validDepartmentIds = viewModel.Departments
    .Select(d => d.Id)
    .ToHashSet();

            if (viewModel.SelectedDepartmentIds.Any(
                id => !validDepartmentIds.Contains(id)))
            {
                ModelState.AddModelError(
                    "SelectedDepartmentIds",
                    "選擇的部門資料無效，請重新選擇。");
            }
            if (id != trainingCourse.CourseId)
     {
         return NotFound();
     }

     // 1. 從資料庫取得原本課程（保留追蹤）
     var existingCourse = await _context.TrainingCourses
         .FirstOrDefaultAsync(c => c.CourseId == id);

     if (existingCourse == null)
     {
         return NotFound();
     }
     // 預設保留資料庫原本的地圖
     trainingCourse.MapEmbedUrl = existingCourse.MapEmbedUrl;

     // 2. 已結束課程不允許修改
     if (HasCourseEnded(existingCourse))
     {
         return BadRequest("課程已結束，無法修改。");
     }

     // 3. 驗證資料
     if (!ModelState.IsValid)
     {
                return View(viewModel);
            }

            // 不允許將課程日期修改成今天以前
            if (trainingCourse.CourseDate < DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError(
                    "TrainingCourse.CourseDate",
                    "課程日期不可早於今天。");

                return View(viewModel);
            }

            if (trainingCourse.EndTime <= trainingCourse.StartTime)
     {
         ModelState.AddModelError(
             "TrainingCourse.EndTime",
             "結束時間必須晚於開始時間。");

                return View(viewModel);
            }

            // 驗證 Google Maps iframe 嵌入網址
            if (!string.IsNullOrWhiteSpace(mapDto.MapEmbedCode))
            {
                var match = Regex.Match(
                    mapDto.MapEmbedCode,
                    "src\\s*=\\s*['\"](?<url>[^'\"]+)['\"]",
                    RegexOptions.IgnoreCase);

                if (!match.Success ||
                    !Uri.TryCreate(
                        match.Groups["url"].Value,
                        UriKind.Absolute,
                        out var mapUri) ||
                    mapUri.Scheme != Uri.UriSchemeHttps ||
                    mapUri.Host != "www.google.com" ||
                    mapUri.AbsolutePath != "/maps/embed")
                {
                    ModelState.AddModelError(
                        "mapDto.MapEmbedCode",
                        "請提供有效的 Google Maps 嵌入程式碼。");

                    // 保留原本地圖，避免驗證失敗後預覽消失
                    trainingCourse.MapEmbedUrl = existingCourse.MapEmbedUrl;

                    return View(viewModel);
                }

                trainingCourse.MapEmbedUrl = mapUri.AbsoluteUri;
            }


            // 4. 判斷是否從啟用改成停用
            bool isDeactivating =
         existingCourse.IsActive && !trainingCourse.IsActive;

     int deletedRegistrations = 0;

     // 5. 如果要停用，檢查課程是否已開始
     if (isDeactivating)
     {
         var startDateTime = existingCourse.CourseDate
             .ToDateTime(existingCourse.StartTime);

         if (DateTime.Now >= startDateTime)
         {
             ModelState.AddModelError(
                 "TrainingCourse.IsActive",
                 "課程已開始，無法停用。");

                    return View(viewModel);
                }

         // 6. 檢查是否已有簽到紀錄
         bool hasRecords = await _context.TrainingRecords
             .AnyAsync(r => r.CourseId == id);

         if (hasRecords)
         {
             ModelState.AddModelError(
                 "TrainingCourse.IsActive",
                 "此課程已有簽到紀錄，無法停用。");

                    return View(viewModel);
                }
     }

     // 7. 開始資料庫交易
     await using var transaction =
         await _context.Database.BeginTransactionAsync();

     try
     {
         // 8. 如果是停用，刪除所有報名紀錄
         if (isDeactivating)
         {
             var registrations = await _context.TrainingRegistrations
                 .Where(r => r.CourseId == id)
                 .ToListAsync();

             deletedRegistrations = registrations.Count;

             _context.TrainingRegistrations.RemoveRange(registrations);
         }

         // 9. 更新允許修改的課程欄位
         existingCourse.CourseName = trainingCourse.CourseName;
         existingCourse.Description = trainingCourse.Description;
         existingCourse.Note = trainingCourse.Note;
         existingCourse.CourseDate = trainingCourse.CourseDate;
         existingCourse.StartTime = trainingCourse.StartTime;
         existingCourse.EndTime = trainingCourse.EndTime;
         existingCourse.Location = trainingCourse.Location;
         existingCourse.Capacity = trainingCourse.Capacity;
         existingCourse.FeedbackFormUrl = trainingCourse.FeedbackFormUrl;
         existingCourse.IsActive = trainingCourse.IsActive;

     // 更新 Google Maps 地圖網址
        if (mapDto.RemoveMap)
     {
     // 管理者勾選移除地圖
        existingCourse.MapEmbedUrl = null;
     }
        else if (!string.IsNullOrWhiteSpace(trainingCourse.MapEmbedUrl))
     {
     // 有輸入新地圖，更新地圖網址
        existingCourse.MapEmbedUrl = trainingCourse.MapEmbedUrl;
     }
                // 沒有輸入新地圖，也沒有勾選移除，保留原本地圖

                // 更新課程開放部門設定

                // 1. 刪除原本的部門設定
                var oldDepartmentSettings = await _context.TrainingCourseDepartments
                    .Where(d => d.CourseId == id)
                    .ToListAsync();

                _context.TrainingCourseDepartments.RemoveRange(oldDepartmentSettings);

                // 2. 建立新的部門設定
                var selectedDepartments = viewModel.SelectedDepartmentIds
                    .Distinct()
                    .Select(departmentId => new TrainingCourseDepartment
                    {
                        CourseId = id,
                        SsoDepartmentId = departmentId
                    })
                    .ToList();

                // 3. 如果有選擇部門，就新增設定
                if (selectedDepartments.Any())
                {
                    _context.TrainingCourseDepartments.AddRange(selectedDepartments);
                }
                // 10. 儲存
                await _context.SaveChangesAsync();

         // 11. 完成交易
         await transaction.CommitAsync();
     }
     catch
     {
         await transaction.RollbackAsync();
         throw;
     }

     // 12. 顯示結果
     if (isDeactivating)
     {
         TempData["Success"] =
             $"課程停用成功，已刪除 {deletedRegistrations} 筆報名紀錄。";
     }
     else
     {
         TempData["Success"] = "課程修改成功。";
     }

     return RedirectToAction(nameof(Index));
 }
        //課程狀態切換
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndCourse(int id)
        {
            var course = await _context.TrainingCourses
                .FindAsync(id);

            if (course == null)
            {
                return NotFound();
            }

            course.IsActive = false;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        

        // 刪除課程
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var trainingCourse = await _context.TrainingCourses
                .FindAsync(id);

            if (trainingCourse == null)
            {
                TempData["Error"] = "找不到此課程，可能已經被刪除。";
                return RedirectToAction(nameof(Index));
            }

            // 1. 檢查是否還有報名紀錄
            bool hasRegistrations = await _context.TrainingRegistrations
                .AnyAsync(r => r.CourseId == id);

            if (hasRegistrations)
            {
                TempData["Error"] =
                    "此課程仍有員工報名紀錄，請先處理報名資料後再刪除。";

                return RedirectToAction(nameof(Index));
            }

            // 2. 檢查是否還有簽到紀錄
            bool hasRecords = await _context.TrainingRecords
                .AnyAsync(r => r.CourseId == id);

            if (hasRecords)
            {
                TempData["Error"] =
                    "此課程仍有簽到紀錄，為保留歷史資料，目前無法刪除。";

                return RedirectToAction(nameof(Index));
            }

            // 3. 執行刪除
            try
            {
                // 先找出這堂課的指定部門
                var courseDepartments = await _context.TrainingCourseDepartments
                    .Where(d => d.CourseId == id)
                    .ToListAsync();

                // 刪除指定部門關聯資料
                _context.TrainingCourseDepartments.RemoveRange(courseDepartments);

                // 刪除課程本身
                _context.TrainingCourses.Remove(trainingCourse);

                await _context.SaveChangesAsync();

                TempData["Success"] = "課程刪除成功。";
            }
            catch (DbUpdateException)
            {
                // 避免資料庫外鍵限制直接顯示例外畫面
                TempData["Error"] =
                    "課程刪除失敗，因為仍有其他相關資料使用此課程。";
            }

            return RedirectToAction(nameof(Index));
        }


        // =========================
        // 查看課程簽到紀錄
        // =========================

        public async Task<IActionResult> AttendanceRecords(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // 找課程
            var course = await _context.TrainingCourses
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            // 找這門課所有報名的人
            var registrations = await _context.TrainingRegistrations
                .Include(r => r.Employee)
                .Where(r => r.CourseId == id)
                .OrderBy(r => r.Employee.EmployeeNo)
                .ToListAsync();

            // 找這門課所有簽到紀錄
            var records = await _context.TrainingRecords
                .Include(r => r.Employee)
                .Where(r => r.CourseId == id)
                .ToListAsync();

            ViewBag.Course = course;
            ViewBag.Records = records;

            return View(registrations);
        }
     
    }
}