using System;
using System.Collections.Generic;

namespace TrainingSystem.Models;

public partial class Employee
{
    public int EmployeeId { get; set; }

    public string EmployeeNo { get; set; } = null!;

    public string EmployeeName { get; set; } = null!;

    public int DepartmentId { get; set; }

    public int AccountLevelId { get; set; }

    public string PasswordHash { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual AccountLevel AccountLevel { get; set; } = null!;

    public virtual Department Department { get; set; } = null!;

    public virtual ICollection<TrainingRecord> TrainingRecords { get; set; } = new List<TrainingRecord>();

    public virtual ICollection<TrainingRegistration> TrainingRegistrations { get; set; } = new List<TrainingRegistration>();
}
