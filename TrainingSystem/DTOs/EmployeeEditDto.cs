namespace TrainingSystem.Models.DTOs
{
    public class EmployeeEditDto
    {
        //修改員工資料
        public int EmployeeId { get; set; }

        public string EmployeeNo { get; set; } = null!;

        public string EmployeeName { get; set; } = null!;

        public int? DepartmentId { get; set; }

        public int AccountLevelId { get; set; }

        public bool IsActive { get; set; }
    }
}