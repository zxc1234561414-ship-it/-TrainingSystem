namespace TrainingSystem.Models.DTOs
{
    public class EmployeeTrainingHoursDto
    {
        //員工時數
        public int EmployeeId { get; set; }

        public string EmployeeNo { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string DepartmentName { get; set; } = string.Empty;

        public decimal TotalHours { get; set; }

        public int Year { get; set; }
        //必修時數
        public decimal RequiredHours { get; set; }
        //選修時數
        public decimal ElectiveHours { get; set; }
    }
}