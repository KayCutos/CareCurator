using System;
using System.Collections.Generic;

namespace CareCurator.Models;

/// <summary>Hồ sơ ứng tuyển được khách hàng hoặc ứng viên gửi vào hệ thống.</summary>
public partial class RecruitmentApplication
{
    public long ApplicationId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string Status { get; set; } = null!;
}
