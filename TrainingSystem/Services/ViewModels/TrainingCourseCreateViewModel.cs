
using TrainingSystem.Models;
using TrainingSystem.Models.SSO;

namespace TrainingSystem.ViewModels;

public class TrainingCourseCreateViewModel
{
    // 課程資料
    public TrainingCourse TrainingCourse { get; set; } = new();

    // SSO 所有部門
    public List<SsoDepartment> Departments { get; set; } = new();

    // 管理者選擇的部門 ID
    public List<int> SelectedDepartmentIds { get; set; } = new();
}
