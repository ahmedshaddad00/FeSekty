using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

public class AdminListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public class AdminDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public List<string> Roles { get; set; } = new();
    public DateTime? LastActive { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreationTime { get; set; }
}

public class AdminStatsDto
{
    public int TotalAdmins { get; set; }
    public int SuperAdmins { get; set; }
    public int ActiveNow { get; set; }
    public int Roles { get; set; }
    public List<string> RoleNames { get; set; } = new();
}
