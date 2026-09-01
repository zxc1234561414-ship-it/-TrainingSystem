using Microsoft.AspNetCore.Authorization;//要有這個權限控制
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
//目前這裡給管理者做使用
using System.Security.Claims;//目前登入者
using TrainingSystem.Services;//使用關鍵字搜尋

namespace TrainingSystem.Controllers
{
    [Authorize(Roles = "教育訓練管理者,系統管理者")]//加入權限控制
    public class TrainingCoursesController : Controller
    {   //管理課程
        private readonly TrainingSystemContext _context;
        private readonly SearchService _searchService;
        private readonly PaginationService _paginationService;
        //建構值
        public TrainingCoursesController(
     TrainingSystemContext context,
     SearchService searchService,
     PaginationService paginationService)
        {
            _context = context;
            _searchService = searchService;
            _paginationService = paginationService;
        }
        // 計算課程時數
        private decimal CalculateCourseHours(TimeOnly startTime, TimeOnly endTime)
        {
            TimeSpan duration = endTime - startTime;

            return (decimal)duration.TotalHours;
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
        public IActionResult Create()
        {
            return View();
        }
        // POST: TrainingCourses/Create===============儲存
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TrainingCourse trainingCourse)
        {

            if (ModelState.IsValid)
            {
                if (trainingCourse.EndTime <= trainingCourse.StartTime)
                {
                    ModelState.AddModelError(
                        "EndTime",
                        "結束時間必須晚於開始時間。");

                    return View(trainingCourse);
                }

                //計算時間沒做儲存
                decimal hours = CalculateCourseHours(
                    trainingCourse.StartTime,
                    trainingCourse.EndTime
                );

                _context.Add(trainingCourse);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            return View(trainingCourse);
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
        // GET: TrainingCourses/Edit/5 修改
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            //防呆課程結束後不能改
            var trainingCourse = await _context.TrainingCourses.FindAsync(id);

            if (trainingCourse == null)
            {
                return NotFound();
            }

            if (!trainingCourse.IsActive)
            {
                return BadRequest("課程已結束，無法修改。");
            }

            return View(trainingCourse);
        }
        // POST: TrainingCourses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            TrainingCourse trainingCourse)

        {

            if (id != trainingCourse.CourseId)
            {
                return NotFound();
            }
            //防呆課程結束後不能改
            var existingCourse = await _context.TrainingCourses
               .AsNoTracking()
               .FirstOrDefaultAsync(c => c.CourseId == id);

            if (existingCourse == null)
            {
                return NotFound();
            }

            if (!existingCourse.IsActive)
            {
                return BadRequest("課程已結束，無法修改。");
            }

            if (ModelState.IsValid)
            {
                if (trainingCourse.EndTime <= trainingCourse.StartTime)
                {
                    ModelState.AddModelError(
                        "EndTime",
                        "結束時間必須晚於開始時間。");

                    return View(trainingCourse);
                }

                try
                {
                    _context.Update(trainingCourse);

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TrainingCourseExists(trainingCourse.CourseId))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(trainingCourse);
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
        //
        //刪除多餘課程
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var trainingCourse = await _context.TrainingCourses
                .FindAsync(id);

            if (trainingCourse == null)
            {
                return NotFound();
            }

            _context.TrainingCourses.Remove(trainingCourse);

            await _context.SaveChangesAsync();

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