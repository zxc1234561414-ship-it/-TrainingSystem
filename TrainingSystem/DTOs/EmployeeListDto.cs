namespace TrainingSystem.Models.DTOs
{
    public class EmployeeListDto
    {
        //查詢員工資料
        public int EmployeeId { get; set; }

        public string EmployeeNo { get; set; } = null!;

        public string EmployeeName { get; set; } = null!;

        public string DepartmentName { get; set; } = null!;

        public string AccountLevelName { get; set; } = null!;

        public bool IsActive { get; set; }
    }
}