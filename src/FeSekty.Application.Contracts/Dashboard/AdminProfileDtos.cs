using System;

namespace FeSekty.Dashboard;

public class AdminProfileDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public bool HasPhoto { get; set; }
    public bool IsActive { get; set; }
    public int? PasswordChangedDaysAgo { get; set; }
    public bool TwoFactorEnabled { get; set; }
}

public class AdminPreferencesDto
{
    public bool EmailNotifications { get; set; } = true;
    public bool NewDriverAlerts { get; set; } = true;
    public bool ComplaintAlerts { get; set; } = true;
    public bool WeeklyReport { get; set; }
}
