namespace TrainingSystem.Models.DTOs
{
    public class TrainingCourseDetailsDto
    {
        public int CourseId { get; set; }

        public string CourseName { get; set; } = null!;

        public string? Description { get; set; }

        public string? Note { get; set; }

        public DateOnly CourseDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public string? Location { get; set; }
        // Google Maps 嵌入網址
        public string? MapEmbedUrl { get; set; }

        public decimal CourseHours { get; set; }

        public bool IsRegistered { get; set; }
    }
}