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
    }
}