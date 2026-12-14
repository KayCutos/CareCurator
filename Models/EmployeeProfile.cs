using System;
using System.Collections.Generic;

namespace CareCurator.Models;

/// <summary>Lưu thông tin chuyên môn và tình trạng làm việc của nhân viên.</summary>
public partial class EmployeeProfile
{
    public long EmployeeId { get; set; }

    public int ExperienceYears { get; set; }

    public string? Skills { get; set; }

    public decimal Rating { get; set; }

    public bool IsAvailable { get; set; }

    public virtual User Employee { get; set; } = null!;
}
