using System;
using FeSekty.Notifications;
using Volo.Abp.Application.Dtos;

namespace FeSekty.Dashboard;

/// <summary>Notification list filter. Category is one of: drivers, rides, complaints, reviews.</summary>
public class NotificationListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public NotificationType? Type { get; set; }
    public string? Category { get; set; }
    public bool UnreadOnly { get; set; }
}

public class NotificationDto : EntityDto<Guid>
{
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? TargetUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreationTime { get; set; }
}

public class NotificationCountsDto
{
    public int All { get; set; }
    public int Unread { get; set; }
    public int Drivers { get; set; }
    public int Rides { get; set; }
    public int Complaints { get; set; }
    public int Reviews { get; set; }
}
