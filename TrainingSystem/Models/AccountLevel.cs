using System;
using System.Collections.Generic;

namespace TrainingSystem.Models;

public partial class AccountLevel
{
    public int AccountLevelId { get; set; }

    public string LevelName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
