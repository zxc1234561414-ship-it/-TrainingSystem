namespace TrainingSystem.Models.DTOs
{
    //一般員工導入這個資訊
    public class TrainingCourseListDto
    {
        public int CourseId { get; set; }

        public string CourseName { get; set; } = null!;

        public string? Description { get; set; }

        public DateOnly CourseDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string? Location { get; set; }
        // 是否已經報名
        public bool IsRegistered { get; set; }
        public bool IsCheckedIn { get; set; }

        public bool IsCourseEnded { get; set; }
    }
}