using TrainingSystem.Models;
using TrainingSystem.Models.DTOs;

namespace TrainingSystem.Services
{
    public class SearchService
    {
        //關鍵字搜尋
        // =========================
        // 課程搜尋
        // =========================
        public IQueryable<TrainingCourse> SearchCourses(
            IQueryable<TrainingCourse> courses,
            string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return courses;
            }

            keyword = keyword.Trim();

            return courses.Where(c =>
                c.CourseName.Contains(keyword) ||
                c.Location.Contains(keyword));
        }


        // 員工搜尋
        public IQueryable<EmployeeListDto> SearchEmployees(
            IQueryable<EmployeeListDto> employees,
            string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return employees;
            }

            keyword = keyword.Trim();

            return employees.Where(e =>
                e.EmployeeNo.Contains(keyword) ||
                e.EmployeeName.Contains(keyword) ||
                e.DepartmentName.Contains(keyword));
        }
        // =========================
        // 員工訓練時數搜尋
        // =========================
        public IQueryable<EmployeeTrainingHoursDto> SearchTrainingHours(
            IQueryable<EmployeeTrainingHoursDto> records,
            string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return records;
            }

            keyword = keyword.Trim();

            return records.Where(r =>
                r.EmployeeNo.Contains(keyword) ||
                r.EmployeeName.Contains(keyword) ||
                r.DepartmentName.Contains(keyword));
        }
    }
}