using System;
using System.Collections.Generic;

namespace TrainingSystem.Models;

public partial class TrainingRecord
{
    public int RecordId { get; set; }

    public int EmployeeId { get; set; }

    public int CourseId { get; set; }

    public DateTime CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public string AttendanceStatus { get; set; } = null!;

    public decimal RecognizedHours { get; set; }

    public virtual TrainingCourse Course { get; set; } = null!;

    public virtual Employee Employee { get; set; } = null!;
}
