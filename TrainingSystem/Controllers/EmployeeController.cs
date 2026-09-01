using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;
using TrainingSystem.Services;

namespace TrainingSystem.Controllers
{
    [Authorize(Roles = "系統管理者")]
    public class EmployeeController : Controller
    {//員工狀態
        private readonly TrainingSystemContext _context;
        private readonly SearchService _searchService;
        private readonly PaginationService _paginationService;

        public EmployeeController(
      TrainingSystemContext context,
      SearchService searchService,
      PaginationService paginationService)
        {
            _context = context;
            _searchService = searchService;
            _paginationService = paginationService;
        }

        // GET: Employee
        public async Task<IActionResult> Index(
     string? searchString,
     int page = 1)
        {
            const int pageSize = 10;

            var employees = _context.Employees
                .Select(e => new EmployeeListDto
                {
                    EmployeeId = e.EmployeeId,
                    EmployeeNo = e.EmployeeNo,
                    EmployeeName = e.EmployeeName,
                    DepartmentName = e.Department.DepartmentName,
                    AccountLevelName = e.AccountLevel.LevelName,
                    IsActive = e.IsActive
                })
                .AsQueryable();

            // 共用搜尋
            employees = _searchService.SearchEmployees(
                employees,
                searchString);

            // 共用分頁
            var result = await _paginationService.PaginateAsync(
                employees.OrderBy(e => e.EmployeeNo),
                page,
                pageSize);

            ViewData["SearchString"] = searchString;

            return View(result);
        }
        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
            {
                return NotFound();
            }

            var model = new EmployeeEditDto
            {
                EmployeeId = employee.EmployeeId,
                EmployeeNo = employee.EmployeeNo,
                EmployeeName = employee.EmployeeName,
                DepartmentId = employee.DepartmentId,
                AccountLevelId = employee.AccountLevelId,
                IsActive = employee.IsActive
            };

            ViewBag.Departments = await _context.Departments
                .Where(d => d.IsActive)
                .ToListAsync();

            ViewBag.AccountLevels = await _context.AccountLevels
                .Where(a => a.IsActive)
                .ToListAsync();

            return View(model);
        }
        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmployeeEditDto model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _context.Departments
                    .Where(d => d.IsActive)
                    .ToListAsync();

                ViewBag.AccountLevels = await _context.AccountLevels
                    .Where(a => a.IsActive)
                    .ToListAsync();

                return View(model);
            }

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.EmployeeId == model.EmployeeId);

            if (employee == null)
            {
                return NotFound();
            }

            employee.EmployeeName = model.EmployeeName;
            employee.DepartmentId = model.DepartmentId;
            employee.AccountLevelId = model.AccountLevelId;
            employee.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}