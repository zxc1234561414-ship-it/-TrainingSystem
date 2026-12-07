namespace TrainingSystem.Models.DTOs
{
    //管理者查看員工上課紀錄
    public class EmployeeTrainingRecordDto
    {
        public int CourseId { get; set; }

        public bool IsElective { get; set; }

        public string CourseName { get; set; } = string.Empty;

        public DateOnly CourseDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string Location { get; set; } = string.Empty;

        public decimal RecognizedHours { get; set; }

        public DateTime CheckInTime { get; set; }
    }
}