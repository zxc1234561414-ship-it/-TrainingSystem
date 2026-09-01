namespace TrainingSystem.Models.DTOs
{
    public class DepartmentDto
    {
        //部門
        public int DepartmentId { get; set; }

        public string DepartmentName { get; set; } = null!;

        public bool IsActive { get; set; }
    }
}