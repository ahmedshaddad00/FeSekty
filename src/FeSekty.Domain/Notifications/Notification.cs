using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Notifications;

/// <summary>An in-app notification. A null UserId means it is for all admins.</summary>
public class Notification : FullAuditedAggregateRoot<Guid>
{
    public Guid? UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Message { get; private set; }
    public string? TargetUrl { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }

    protected Notification()
    {
    }

    public Notification(Guid id, Guid? userId, NotificationType type, string title, string? message,
        string? targetUrl = null) : base(id)
    {
        UserId = userId;
        Type = type;
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), NotificationConsts.MaxTitleLength).Trim();
        Message = Check.Length(message, nameof(message), NotificationConsts.MaxMessageLength);
        TargetUrl = Check.Length(targetUrl, nameof(targetUrl), NotificationConsts.MaxTargetUrlLength);
    }

    public void MarkAsRead(DateTime now)
    {
        if (IsRead)
        {
            return;
        }
        IsRead = true;
        ReadAt = now;
    }
}
