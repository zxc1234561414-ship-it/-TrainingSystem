using System;
using System.Collections.Generic;

namespace TrainingSystem.Models;

public partial class TrainingCourse
{
    public int CourseId { get; set; }

    public string CourseName { get; set; } = null!;

    public string? Description { get; set; }

    public string? Note { get; set; }

    public DateOnly CourseDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public string? Location { get; set; }

    // Google Maps 嵌入網址（選填）
    public string? MapEmbedUrl { get; set; }

    // Google 表單回覆後台網址
    public string? FeedbackFormUrl { get; set; }

    public int? Capacity { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TrainingRecord> TrainingRecords { get; set; } = new List<TrainingRecord>();

    public virtual ICollection<TrainingRegistration> TrainingRegistrations { get; set; } = new List<TrainingRegistration>();
}
