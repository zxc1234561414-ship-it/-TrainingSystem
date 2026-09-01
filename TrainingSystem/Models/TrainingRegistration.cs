using System;
using System.Collections.Generic;

namespace TrainingSystem.Models;

public partial class TrainingRegistration
{
    public int RegistrationId { get; set; }

    public int EmployeeId { get; set; }

    public int CourseId { get; set; }

    public DateTime RegisteredAt { get; set; }

    public string Status { get; set; } = null!;

    public virtual TrainingCourse Course { get; set; } = null!;

    public virtual Employee Employee { get; set; } = null!;
}
