using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;

namespace TrainingSystem.Controllers
{
    [Authorize(Roles = "系統管理者")]
    public class DepartmentController : Controller
    {//建立部門
        private readonly TrainingSystemContext _context;

        public DepartmentController(TrainingSystemContext context)
        {
            _context = context;
        }

        // GET: Department
        public async Task<IActionResult> Index()
        {
            var departments = await _context.Departments
                .Select(d => new DepartmentDto
                {
                    DepartmentId = d.DepartmentId,
                    DepartmentName = d.DepartmentName,
                    IsActive = d.IsActive
                })
                .OrderBy(d => d.DepartmentName)
                .ToListAsync();

            return View(departments);
        }
        // GET: Department/Create
        public IActionResult Create()
        {
            return View();
        }
        // POST: Department/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DepartmentDto model)
        {
            // 檢查部門名稱是否為空
            if (string.IsNullOrWhiteSpace(model.DepartmentName))
            {
                ModelState.AddModelError(
                    "DepartmentName",
                    "請輸入部門名稱。");
            }

            // 檢查部門名稱是否重複
            bool departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentName == model.DepartmentName);

            if (departmentExists)
            {
                ModelState.AddModelError(
                    "DepartmentName",
                    "這個部門已經存在。");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var department = new Department
            {
                DepartmentName = model.DepartmentName,
                IsActive = true
            };

            _context.Departments.Add(department);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        // GET: Department/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var department = await _context.Departments
                .FirstOrDefaultAsync(d => d.DepartmentId == id);

            if (department == null)
            {
                return NotFound();
            }

            var model = new DepartmentDto
            {
                DepartmentId = department.DepartmentId,
                DepartmentName = department.DepartmentName,
                IsActive = department.IsActive
            };

            return View(model);
        }

        // POST: Department/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DepartmentDto model)
        {
            if (string.IsNullOrWhiteSpace(model.DepartmentName))
            {
                ModelState.AddModelError(
                    "DepartmentName",
                    "請輸入部門名稱。");
            }

            // 檢查是否有其他部門使用相同名稱
            bool departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentName == model.DepartmentName &&
                    d.DepartmentId != model.DepartmentId);

            if (departmentExists)
            {
                ModelState.AddModelError(
                    "DepartmentName",
                    "這個部門名稱已經存在。");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.DepartmentId == model.DepartmentId);

            if (department == null)
            {
                return NotFound();
            }

            department.DepartmentName = model.DepartmentName;
            department.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}