using System;
using System.Linq;
using System.Threading.Tasks;
using FeSekty.Notifications;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.Notifications)]
public class NotificationAppService : FeSektyAppService, INotificationAppService
{
    private static readonly NotificationType[] DriverTypes = { NotificationType.DriverApplication, NotificationType.UserBanned };
    private static readonly NotificationType[] RideTypes = { NotificationType.RideCancelled, NotificationType.Route };

    private readonly IRepository<Notification, Guid> _notifications;

    public NotificationAppService(IRepository<Notification, Guid> notifications)
    {
        _notifications = notifications;
    }

    public async Task<PagedResultDto<NotificationDto>> GetListAsync(NotificationListInput input)
    {
        var query = await MineAsync();

        if (input.Type.HasValue)
        {
            query = query.Where(x => x.Type == input.Type);
        }

        query = (input.Category ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "drivers" => query.Where(x => DriverTypes.Contains(x.Type)),
            "rides" => query.Where(x => RideTypes.Contains(x.Type)),
            "complaints" => query.Where(x => x.Type == NotificationType.Complaint),
            "reviews" => query.Where(x => x.Type == NotificationType.Review),
            _ => query
        };

        if (input.UnreadOnly)
        {
            query = query.Where(x => !x.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim();
            query = query.Where(x => x.Title.Contains(f) || x.Message!.Contains(f));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderByDescending(x => x.CreationTime)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Type = x.Type,
                Title = x.Title,
                Message = x.Message,
                TargetUrl = x.TargetUrl,
                IsRead = x.IsRead,
                CreationTime = x.CreationTime
            }));

        return new PagedResultDto<NotificationDto>(total, items);
    }

    public async Task<NotificationCountsDto> GetCountsAsync()
    {
        var query = await MineAsync();
        return new NotificationCountsDto
        {
            All = await AsyncExecuter.CountAsync(query),
            Unread = await AsyncExecuter.CountAsync(query.Where(x => !x.IsRead)),
            Drivers = await AsyncExecuter.CountAsync(query.Where(x => DriverTypes.Contains(x.Type))),
            Rides = await AsyncExecuter.CountAsync(query.Where(x => RideTypes.Contains(x.Type))),
            Complaints = await AsyncExecuter.CountAsync(query.Where(x => x.Type == NotificationType.Complaint)),
            Reviews = await AsyncExecuter.CountAsync(query.Where(x => x.Type == NotificationType.Review))
        };
    }

    public async Task<int> GetUnreadCountAsync()
    {
        var query = await MineAsync();
        return await AsyncExecuter.CountAsync(query.Where(x => !x.IsRead));
    }

    public async Task MarkAsReadAsync(Guid id)
    {
        var query = await MineAsync();
        var notification = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == id))
                           ?? throw new EntityNotFoundException(typeof(Notification), id);
        notification.MarkAsRead(Clock.Now);
        await _notifications.UpdateAsync(notification);
    }

    public async Task MarkAllAsReadAsync()
    {
        var query = await MineAsync();
        var unread = await AsyncExecuter.ToListAsync(query.Where(x => !x.IsRead));
        foreach (var notification in unread)
        {
            notification.MarkAsRead(Clock.Now);
        }
        await _notifications.UpdateManyAsync(unread);
    }

    private async Task<IQueryable<Notification>> MineAsync()
    {
        var userId = CurrentUser.Id;
        var query = await _notifications.GetQueryableAsync();
        return query.Where(x => x.UserId == null || x.UserId == userId);
    }
}
